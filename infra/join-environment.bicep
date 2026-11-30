// Used by main.bicep when the app runs in an existing Container Apps environment in another resource group:
// lets the GitHub deploy identity attach the app to that environment – and nothing else (no changes to the environment).

param environmentName string
param principalId string
param roleName string

resource environment 'Microsoft.App/managedEnvironments@2024-03-01' existing = {
  name: environmentName
}

resource joinRole 'Microsoft.Authorization/roleDefinitions@2022-04-01' = {
  name: guid(resourceGroup().id, roleName)
  properties: {
    roleName: roleName
    description: 'Read a Container Apps environment and attach container apps to it.'
    type: 'CustomRole'
    permissions: [
      {
        actions: [
          'Microsoft.App/managedEnvironments/read'
          'Microsoft.App/managedEnvironments/join/action'
        ]
      }
    ]
    assignableScopes: [ resourceGroup().id ]
  }
}

resource joinAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(environment.id, principalId, joinRole.id)
  scope: environment
  properties: {
    roleDefinitionId: joinRole.id
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}
