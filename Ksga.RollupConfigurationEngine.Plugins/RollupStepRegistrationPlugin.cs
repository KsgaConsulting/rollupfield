using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Ksga.RollupConfigurationEngine.Dataverse.ConfigurationRules;
using Ksga.RollupConfigurationEngine.Dataverse.Steps;

namespace Ksga.RollupConfigurationEngine.Plugins
{
    public sealed class RollupStepRegistrationPlugin : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
            => PluginErrorHandler.Run(serviceProvider, ExecuteCore);

        private void ExecuteCore(IServiceProvider serviceProvider)
        {
            var context = (IPluginExecutionContext)
                serviceProvider.GetService(typeof(IPluginExecutionContext));

            var tracing = (ITracingService)
                serviceProvider.GetService(typeof(ITracingService));

            var serviceFactory = (IOrganizationServiceFactory)
                serviceProvider.GetService(typeof(IOrganizationServiceFactory));

            if (!context.InputParameters.Contains("Target"))
                return;

            var service = serviceFactory.CreateOrganizationService(null);

            Entity configuration;

            if (context.InputParameters["Target"] is EntityReference reference)
            {
                if (reference.LogicalName != RollupConfigurationFields.Entity
                    || !context.PreEntityImages.Contains("PreImage"))
                {
                    return;
                }

                configuration = context.PreEntityImages["PreImage"];
            }
            else if (context.InputParameters["Target"] is Entity target
                && target.LogicalName == RollupConfigurationFields.Entity)
            {
                configuration = service.Retrieve(
                    RollupConfigurationFields.Entity,
                    target.Id,
                    new ColumnSet(RollupConfigurationFields.ChildEntity, RollupConfigurationFields.ParentEntity));
            }
            else
            {
                return;
            }

            var synchronizer = new RollupStepSynchronizer(
                typeof(RollupConfigurationEnginePlugin).FullName,
                typeof(RollupParentTriggerPlugin).FullName);

            var childEntity = configuration.GetAttributeValue<string>(RollupConfigurationFields.ChildEntity);
            var parentEntity = configuration.GetAttributeValue<string>(RollupConfigurationFields.ParentEntity);

            if (!string.IsNullOrWhiteSpace(childEntity))
                synchronizer.Synchronize(service, childEntity!, message => tracing.Trace("{0}", message));

            if (!string.IsNullOrWhiteSpace(parentEntity))
                synchronizer.SynchronizeParent(service, parentEntity!, message => tracing.Trace("{0}", message));
        }
    }
}
