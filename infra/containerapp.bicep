@description('Azure region containing the Container Apps environment and registry.')
param location string = resourceGroup().location

@description('Globally unique Container App name.')
@minLength(2)
@maxLength(32)
param appName string

@description('Name of the Container Apps environment created by foundation.bicep.')
param environmentName string

@description('Name of the private Azure Container Registry created by foundation.bicep.')
param registryName string

@description('Resource ID of the user-assigned identity granted AcrPull by foundation.bicep.')
param acrPullIdentityResourceId string

@description('Full image reference already pushed to the registry, including tag.')
param containerImage string

@description('Supabase PostgreSQL connection string. Supplied as a secure deployment parameter.')
@secure()
param databaseConnectionString string

@description('FoodShareUSA JWT signing key; use a random value of at least 32 bytes.')
@secure()
param jwtSigningKey string

@description('Supabase public anon/publishable key used by the API to validate Auth sessions.')
@secure()
param supabaseAnonKey string

@description('Supabase project URL.')
param supabaseUrl string = 'https://ucpabdxumjhqcjftxdtz.supabase.co'

@description('Optional SMTP server host for production password-reset emails.')
param smtpHost string = ''

@description('Optional sender address for production password-reset emails.')
param smtpFrom string = ''

@description('SMTP server port.')
param smtpPort int = 587

@description('Whether SMTP uses TLS.')
param smtpEnableSsl bool = true

@description('Optional SMTP username, supplied as a secure deployment parameter.')
@secure()
param smtpUserName string = ''

@description('Optional SMTP password, supplied as a secure deployment parameter.')
@secure()
param smtpPassword string = ''

var smtpSecrets = concat(
  empty(smtpPassword) ? [] : [{ name: 'smtp-password', value: smtpPassword }],
  empty(smtpUserName) ? [] : [{ name: 'smtp-username', value: smtpUserName }]
)
var smtpEnvironmentVariables = concat(
  empty(smtpHost) ? [] : [{ name: 'Email__Smtp__Host', value: smtpHost }],
  empty(smtpFrom) ? [] : [{ name: 'Email__Smtp__From', value: smtpFrom }],
  [{ name: 'Email__Smtp__Port', value: string(smtpPort) }],
  [{ name: 'Email__Smtp__EnableSsl', value: string(smtpEnableSsl) }],
  empty(smtpUserName) ? [] : [{ name: 'Email__Smtp__UserName', secretRef: 'smtp-username' }],
  empty(smtpPassword) ? [] : [{ name: 'Email__Smtp__Password', secretRef: 'smtp-password' }]
)

resource registry 'Microsoft.ContainerRegistry/registries@2026-11-01' existing = {
  name: registryName
}

resource environment 'Microsoft.App/managedEnvironments@2026-07-01' existing = {
  name: environmentName
}

// The foundation deployment grants this identity ACR access before the app is created.
resource api 'Microsoft.App/containerApps@2026-07-01' = {
  name: appName
  location: location
  identity: {
	type: 'UserAssigned'
	userAssignedIdentities: {
	  '${acrPullIdentityResourceId}': {}
	}
  }
  properties: {
	managedEnvironmentId: environment.id
	configuration: {
	  activeRevisionsMode: 'Single'
	  registries: [
		{
		  server: registry.properties.loginServer
		  identity: acrPullIdentityResourceId
		}
	  ]
	  secrets: concat([
		{
		  name: 'orders-connection'
		  value: databaseConnectionString
		}
		{
		  name: 'jwt-signing-key'
		  value: jwtSigningKey
		}
		{
		  name: 'supabase-anon-key'
		  value: supabaseAnonKey
		}
	  ], smtpSecrets)
      ingress: {
		external: true
		allowInsecure: false
		targetPort: 8080
		transport: 'auto'
		traffic: [
		  {
			latestRevision: true
			weight: 100
		  }
		]
	  }
	}
	template: {
	  containers: [
		{
		  name: 'foodshareusa-api'
		  image: containerImage
		  env: concat([
			{
			  name: 'ASPNETCORE_ENVIRONMENT'
			  value: 'Production'
			}
			{
			  name: 'ASPNETCORE_HTTP_PORTS'
			  value: '8080'
			}
			{
			  name: 'ConnectionStrings__Orders'
			  secretRef: 'orders-connection'
			}
			{
			  name: 'Auth__SigningKey'
			  secretRef: 'jwt-signing-key'
			}
			{
			  name: 'Supabase__Url'
			  value: supabaseUrl
			}
			{
			  name: 'Supabase__AnonKey'
			  secretRef: 'supabase-anon-key'
			}
		  ], smtpEnvironmentVariables)
          resources: {
			cpu: json('0.5')
			memory: '1Gi'
		  }
		  probes: [
			{
			  type: 'Readiness'
			  httpGet: {
				path: '/health/ready'
				port: 8080
				scheme: 'HTTP'
			  }
			  initialDelaySeconds: 10
			  periodSeconds: 10
			  timeoutSeconds: 5
			  failureThreshold: 3
			}
		  ]
		}
	  ]
	  scale: {
		minReplicas: 1
		maxReplicas: 3
	  }
	}
  }
}

output apiBaseUrl string = 'https://${api.properties.configuration.ingress.fqdn}/'
output readinessUrl string = 'https://${api.properties.configuration.ingress.fqdn}/health/ready'
