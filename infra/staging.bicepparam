using './main.bicep'

param applicationName = 'long-polling'
param environmentName = 'staging'
param location = 'eastus2'
param locationCode = 'eus2'
param appServicePlanSkuName = 'B1'
param linuxFxVersion = 'DOTNETCORE|11.0'
param additionalTags = {
  purpose: 'educational-demo'
}
