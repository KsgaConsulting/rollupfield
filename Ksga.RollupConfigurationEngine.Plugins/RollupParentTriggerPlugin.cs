using System;
using Microsoft.Xrm.Sdk;
using Ksga.RollupConfigurationEngine.Core.Configuration;
using Ksga.RollupConfigurationEngine.Dataverse.Execution;

namespace Ksga.RollupConfigurationEngine.Plugins
{
    public sealed class RollupParentTriggerPlugin : IPlugin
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

            tracing.Trace($"RollupParentTriggerPlugin START — Message: {context.MessageName}");

            if (context.MessageName != "Update"
                || !context.InputParameters.Contains("Target")
                || context.InputParameters["Target"] is not Entity target)
            {
                tracing.Trace("RollupParentTriggerPlugin EXIT — no Update target.");
                return;
            }

            new DataverseRollupOrchestrationService().ExecuteForParentTrigger(
                serviceFactory.CreateOrganizationService(null),
                target,
                tracing,
                context.Mode == (int)RollupExecutionMode.Asynchronous
                    ? RollupExecutionMode.Asynchronous
                    : RollupExecutionMode.Synchronous);

            tracing.Trace("RollupParentTriggerPlugin END");
        }
    }
}
