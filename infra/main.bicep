// Regneræven on Azure – as cheap as possible (≈ 0 kr. when nobody uses it):
//  - Azure Container Apps (Consumption, scales to zero, 0.25 vCPU / 0.5 GiB) – within the monthly free grant
//  - the data is one SQLite file inside the container; Litestream copies every change to Blob Storage (a few øre a month)
//  - the app logs in to Blob Storage with a managed identity – no storage keys anywhere (shared keys are turned off)
//  - no Log Analytics workspace (logs cost money); use "az containerapp logs show" when needed
//    (with environmentId the app joins an existing environment instead, and its logs go wherever that one sends them)
//  - optional budget alert by e-mail
//  - optional admin area signed in with Microsoft Entra ID (app registration: infra/admin-app.ps1)
//  - optional automatic deployment from GitHub Actions (OIDC – no Azure secrets stored in GitHub)
// Deploy: see docs/azure.md

@description('Azure region. Choose one in the EU – the app stores children\'s data.')
param location string = resourceGroup().location

@description('Short name used in all resource names (lowercase letters and numbers).')
@maxLength(12)
param name string = 'regneraeven'

@description('Container image, e.g. ghcr.io/mithione/regne-raeven:latest')
param image string

@description('Container registry (ghcr.io for GitHub Container Registry).')
param registryServer string = 'ghcr.io'

@description('User name for the registry (your GitHub user name).')
param registryUsername string

@description('Token that can read the image (GitHub personal access token with read:packages).')
@secure()
param registryPassword string

@description('Optional code that works any number of times to create a family. Empty = only one-time invitations from the admin page.')
@secure()
param inviteCode string = ''

@description('Entra ID tenant id for the admin area (printed by infra/admin-app.ps1). Empty = no admin area.')
param adminTenantId string = ''

@description('Client id of the admin app registration (printed by infra/admin-app.ps1). Empty = no admin area.')
param adminClientId string = ''

@description('Contact shown on the privacy page (/privatliv), e.g. an e-mail address families can write to. Empty = "the person who gave you the invitation code".')
param privacyContact string = ''

@description('E-mail for the budget alert. Empty = no budget.')
param budgetEmail string = ''

@description('Monthly budget in the subscription\'s currency. You get an e-mail at 80 % used and when the forecast passes 100 %.')
param budgetAmount int = 25

@description('First month of the budget (must be the 1st of a month). Keep it unchanged on later deployments.')
param budgetStartDate string = '2026-12-01'

@description('GitHub repository (owner/name) that may deploy new images from its main branch, e.g. Mithione/regne-raeven. Empty = no automatic deployment.')
param githubRepo string = ''

@description('Start of the subject in GitHub\'s OIDC token, when the repository uses immutable subjects (owner and repo ids), e.g. repo:Mithione@38582221/regne-raeven@1469081235. Find it with: gh api repos/<owner>/<name>/actions/oidc/customization/sub (sub_claim_prefix). Empty = repo:<githubRepo>.')
param githubSubjectPrefix string = ''

@description('Resource id of an existing Container Apps environment to run in (a subscription may only have one per region). Empty = create a new one.')
param environmentId string = ''

var suffix = uniqueString(resourceGroup().id)
var storageName = take(toLower('${name}${suffix}'), 24)
var blobContainerName = 'litestream'
// Built-in role "Storage Blob Data Contributor".
var blobDataContributor = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', 'ba92f5b4-2d11-453d-a403-e96b0029c9fe')
var contributor = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', 'b24988ac-6180-42a0-ab88-20f7382dd24c')
var reader = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', 'acdd72a7-3385-48ef-bd42-f606fba81ae7')
var deployFromGitHub = !empty(githubRepo)
var githubSubject = '${empty(githubSubjectPrefix) ? 'repo:${githubRepo}' : githubSubjectPrefix}:ref:refs/heads/main'
var shareEnvironment = !empty(environmentId)

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${name}-id'
  location: location
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageName
  location: location
  kind: 'StorageV2'
  sku: { name: 'Standard_LRS' }
  properties: {
    accessTier: 'Hot'
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false // only Entra ID (the managed identity) can read and write
    defaultToOAuthAuthentication: true
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
  properties: {
    // A deleted or overwritten backup file can be brought back for 7 days.
    deleteRetentionPolicy: { enabled: true, days: 7 }
    containerDeleteRetentionPolicy: { enabled: true, days: 7 }
  }
}

resource blobContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobService
  name: blobContainerName
  properties: { publicAccess: 'None' }
}

// The app may read and write blobs in this storage account – nothing else.
resource blobAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(storage.id, identity.id, blobDataContributor)
  scope: storage
  properties: {
    roleDefinitionId: blobDataContributor
    principalId: identity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource environment 'Microsoft.App/managedEnvironments@2024-03-01' = if (!shareEnvironment) {
  name: '${name}-env'
  location: location
  properties: {
    // No appLogsConfiguration → no Log Analytics workspace and no log costs.
  }
}

resource app 'Microsoft.App/containerApps@2024-03-01' = {
  name: name
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${identity.id}': {} }
  }
  properties: {
    managedEnvironmentId: shareEnvironment ? environmentId : environment.id
    configuration: {
      // Only one version runs at a time: two copies writing to the same backup would lose data.
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false
      }
      registries: [
        {
          server: registryServer
          username: registryUsername
          passwordSecretRef: 'registry-password'
        }
      ]
      // Container Apps refuses empty secrets, so the invite code is only added when there is one.
      secrets: concat(
        [ { name: 'registry-password', value: registryPassword } ],
        empty(inviteCode) ? [] : [ { name: 'invite-code', value: inviteCode } ]
      )
    }
    template: {
      containers: [
        {
          name: 'regneraeven'
          image: image
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: concat(empty(inviteCode) ? [] : [ { name: 'Registration__InviteCode', secretRef: 'invite-code' } ], [
            { name: 'Admin__TenantId', value: adminTenantId }
            { name: 'Admin__ClientId', value: adminClientId }
            { name: 'Privacy__Contact', value: privacyContact }
            { name: 'LITESTREAM_AZURE_ACCOUNT_NAME', value: storage.name }
            // Which managed identity Litestream (Azure SDK) logs in with.
            { name: 'AZURE_CLIENT_ID', value: identity.properties.clientId }
          ])
          volumeMounts: [
            { volumeName: 'data', mountPath: '/data' }
          ]
          probes: [
            {
              type: 'Liveness'
              httpGet: { path: '/healthz', port: 8080 }
              initialDelaySeconds: 15
              periodSeconds: 30
            }
          ]
        }
      ]
      // Survives a container restart inside the same replica; a new replica restores from Blob Storage.
      volumes: [
        { name: 'data', storageType: 'EmptyDir' }
      ]
      scale: {
        minReplicas: 0 // scale to zero when nobody uses it → no cost
        maxReplicas: 1 // never more than one: SQLite + Litestream need a single writer
        rules: [
          {
            name: 'http'
            http: { metadata: { concurrentRequests: '30' } }
          }
        ]
      }
    }
  }
  dependsOn: [ blobAccess, blobContainer ]
}

resource budget 'Microsoft.Consumption/budgets@2023-05-01' = if (!empty(budgetEmail)) {
  name: '${name}-budget'
  properties: {
    category: 'Cost'
    amount: budgetAmount
    timeGrain: 'Monthly'
    timePeriod: { startDate: budgetStartDate }
    notifications: {
      actual80: {
        enabled: true
        operator: 'GreaterThanOrEqualTo'
        threshold: 80
        thresholdType: 'Actual'
        contactEmails: [ budgetEmail ]
      }
      forecast100: {
        enabled: true
        operator: 'GreaterThan'
        threshold: 100
        thresholdType: 'Forecasted'
        contactEmails: [ budgetEmail ]
      }
    }
  }
}

output url string = 'https://${app.properties.configuration.ingress.fqdn}'
output storageAccount string = storage.name

// ---- Automatic deployment from GitHub Actions -------------------------------------------------------------------
// GitHub signs a short-lived token for each workflow run; Entra ID trusts it only for pushes to main in this repository.
// The identity may change the container app (new image) and read the resource group – nothing else.

resource deployIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = if (deployFromGitHub) {
  name: '${name}-deploy'
  location: location
}

resource deployFromMain 'Microsoft.ManagedIdentity/userAssignedIdentities/federatedIdentityCredentials@2023-01-31' = if (deployFromGitHub) {
  parent: deployIdentity
  name: 'github-main'
  properties: {
    issuer: 'https://token.actions.githubusercontent.com'
    subject: githubSubject
    audiences: [ 'api://AzureADTokenExchange' ]
  }
}

resource deployCanUpdateApp 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (deployFromGitHub) {
  name: guid(app.id, '${name}-deploy', contributor)
  scope: app
  properties: {
    roleDefinitionId: contributor
    principalId: deployIdentity!.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource deployCanRead 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (deployFromGitHub) {
  name: guid(resourceGroup().id, '${name}-deploy', reader)
  properties: {
    roleDefinitionId: reader
    principalId: deployIdentity!.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// In a shared environment (another resource group), updating the app also needs "join" on that environment.
module deployCanJoinEnvironment 'join-environment.bicep' = if (deployFromGitHub && shareEnvironment) {
  name: '${name}-deploy-join'
  scope: resourceGroup(split(environmentId, '/')[2], split(environmentId, '/')[4])
  params: {
    environmentName: last(split(environmentId, '/'))
    principalId: deployIdentity!.properties.principalId
    roleName: '${name} deploy: join Container Apps environment'
  }
}

// Repository variables for GitHub (Settings → Secrets and variables → Actions → Variables). None of them are secrets.
output githubVariables object = deployFromGitHub ? {
  AZURE_CLIENT_ID: deployIdentity!.properties.clientId
  AZURE_TENANT_ID: tenant().tenantId
  AZURE_SUBSCRIPTION_ID: subscription().subscriptionId
  AZURE_RESOURCE_GROUP: resourceGroup().name
  AZURE_CONTAINERAPP: app.name
} : {}
