#Requires -Version 7
<#
.SYNOPSIS
  Opretter (eller opdaterer) app-registreringen til Regnerævens admin-del i Microsoft Entra ID,
  og giver dig selv rollen "Admin". Kan køres igen, fx når hjemmesiden får et nyt domæne.

.DESCRIPTION
  - App-registrering kun for din egen tenant (AzureADMyOrg) med app-rollen "Admin".
  - Kun log ind (ID-token via form_post) – der laves ingen client secret.
  - "Assignment required" er slået til: kun brugere med rollen kan overhovedet logge ind på appen.
  - Til sidst skrives værdierne til main.bicep (adminTenantId og adminClientId).

  Kræver Azure CLI, "az login" med en konto, der må oprette app-registreringer, og PowerShell 7.

.EXAMPLE
  ./infra/admin-app.ps1 -AppUrl https://regneraeven.blueriver-12345.swedencentral.azurecontainerapps.io
#>
param(
    [Parameter(Mandatory)] [string] $AppUrl,
    [string] $DisplayName = 'Regneraeven admin',
    # Lokal udvikling (dotnet run --launch-profile local). Admin-login kræver https.
    [string[]] $ExtraUrls = @('https://localhost:7188')
)
$ErrorActionPreference = 'Stop'

function Invoke-Az {
    $output = & az @args
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') fejlede." }
    $output
}

$redirects = @(@($AppUrl) + $ExtraUrls | ForEach-Object { $_.TrimEnd('/') + '/admin/signin-oidc' })
$tenantId = Invoke-Az account show --query tenantId -o tsv

# 1. App-registreringen
$app = Invoke-Az ad app list --display-name $DisplayName --query '[0]' -o json | ConvertFrom-Json
if ($app) {
    Write-Host "Opdaterer app-registreringen '$DisplayName' ($($app.appId))"
    $roleId = ($app.appRoles | Where-Object value -eq 'Admin').id
    if (-not $roleId) { throw "App-registreringen '$DisplayName' findes, men har ingen app-rolle 'Admin'." }
    Invoke-Az ad app update --id $app.appId --web-redirect-uris @redirects --enable-id-token-issuance true | Out-Null
}
else {
    Write-Host "Opretter app-registreringen '$DisplayName'"
    $roleId = [guid]::NewGuid().ToString()
    $rolesFile = New-TemporaryFile
    ConvertTo-Json -Depth 5 -InputObject @(@{
            allowedMemberTypes = @('User')
            description        = 'Kan administrere Regneraeven: invitationer, nulstilling og sletning af familier'
            displayName        = 'Admin'
            id                 = $roleId
            isEnabled          = $true
            value              = 'Admin'
        }) | Set-Content $rolesFile -Encoding utf8
    try {
        $app = Invoke-Az ad app create --display-name $DisplayName --sign-in-audience AzureADMyOrg `
            --web-redirect-uris @redirects --enable-id-token-issuance true --app-roles "@$rolesFile" -o json | ConvertFrom-Json
    }
    finally { Remove-Item $rolesFile }
}

# 2. Service principal (enterprise application) – kun tildelte brugere må logge ind
$sp = Invoke-Az ad sp list --filter "appId eq '$($app.appId)'" --query '[0]' -o json | ConvertFrom-Json
if (-not $sp) { $sp = Invoke-Az ad sp create --id $app.appId -o json | ConvertFrom-Json }
Invoke-Az ad sp update --id $sp.id --set appRoleAssignmentRequired=true | Out-Null

# 3. Giv dig selv rollen "Admin"
$me = Invoke-Az ad signed-in-user show --query id -o tsv
$assigned = Invoke-Az rest --method GET --uri "https://graph.microsoft.com/v1.0/servicePrincipals/$($sp.id)/appRoleAssignedTo" -o json | ConvertFrom-Json
if (-not ($assigned.value | Where-Object { $_.principalId -eq $me -and $_.appRoleId -eq $roleId })) {
    Write-Host 'Giver dig rollen Admin'
    $bodyFile = New-TemporaryFile
    @{ principalId = $me; resourceId = $sp.id; appRoleId = $roleId } | ConvertTo-Json | Set-Content $bodyFile -Encoding utf8
    try {
        Invoke-Az rest --method POST --uri "https://graph.microsoft.com/v1.0/servicePrincipals/$($sp.id)/appRoleAssignedTo" `
            --headers 'Content-Type=application/json' --body "@$bodyFile" | Out-Null
    }
    finally { Remove-Item $bodyFile }
}

Write-Host ''
Write-Host 'Færdig. Brug disse værdier i main.bicep:'
Write-Host "  adminTenantId=$tenantId adminClientId=$($app.appId)"
Write-Host "Admin-delen ligger på $($AppUrl.TrimEnd('/'))/admin"
