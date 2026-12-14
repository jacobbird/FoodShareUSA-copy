@description('Azure region for the Container Apps environment, registry, and logs.')
param location string = resourceGroup().location

@description('Lowercase prefix used for Azure resource names.')
@minLength(3)
@maxLength(12)
param namePrefix string = 'foodshareusa'

var suffix = uniqueString(subscription().id, resourceGroup().id)
var registryName = '${namePrefix}${suffix}'
var acrPullIdentityName = '${namePrefix}-acr-pull-${suffix}'
var environmentName = '${namePrefix}-env-${suffix}'
var workspaceName = '${namePrefix}-logs-${suffix}'
var acrPullRoleId = '7f951dda-4ed3-4680-a7ca-43fe172d538d'

// Centralized ACA logs have a bounded retention period to control storage costs.
resource logWorkspace 'Microsoft.OperationalInsights/workspaces@2026-03-01' = {
  name: workspaceName
  location: location
  properties: {
	retentionInDays: 30
	sku: {
	  name: 'PerGB2018'
	}
  }
}

// ACR admin and anonymous pulls stay disabled; the app uses managed identity for image pulls.
resource registry 'Microsoft.ContainerRegistry/registries@2026-11-01' = {
  name: registryName
  location: location
  sku: {
	name: 'Basic'
  }
  properties: {
	adminUserEnabled: false
	anonymousPullEnabled: false
  }
}

resource acrPullIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: acrPullIdentityName
  location: location
}

resource acrPullAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(registry.id, acrPullIdentity.id, acrPullRoleId)
  scope: registry
  properties: {
	roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', acrPullRoleId)
	principalId: acrPullIdentity.properties.principalId
	principalType: 'ServicePrincipal'
  }
}

resource containerAppsEnvironment 'Microsoft.App/managedEnvironments@2026-07-01' = {
  name: environmentName
  location: location
  properties: {
	appLogsConfiguration: {
	  destination: 'log-analytics'
	  logAnalyticsConfiguration: {
		customerId: logWorkspace.properties.customerId
		sharedKey: logWorkspace.listKeys().primarySharedKey
	  }
	}
  }
}

output registryName string = registry.name
output registryLoginServer string = registry.properties.loginServer
output acrPullIdentityResourceId string = acrPullIdentity.id
output environmentName string = containerAppsEnvironment.name
output location string = location
