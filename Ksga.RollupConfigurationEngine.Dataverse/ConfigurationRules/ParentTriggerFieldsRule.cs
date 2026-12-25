using Ksga.RollupConfigurationEngine.Core.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Xrm.Sdk;
using Ksga.RollupConfigurationEngine.Dataverse.Metadata;
using Ksga.RollupConfigurationEngine.Dataverse.Steps;

namespace Ksga.RollupConfigurationEngine.Dataverse.ConfigurationRules
{
    public sealed class ParentTriggerFieldsRule : IRollupConfigurationRule
    {
        private static readonly Regex LogicalNamePattern = new Regex("^[a-z_][a-z0-9_]*$");

        private readonly IFieldMetadataProvider _metadata;

        public ParentTriggerFieldsRule()
            : this(new DataverseFieldMetadataProvider())
        {
        }

        public ParentTriggerFieldsRule(IFieldMetadataProvider metadata)
        {
            _metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
        }

        public void Apply(RollupConfigurationRuleContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            if (!context.IsCreate && !context.IsUpdate)
                return;

            if (!context.Target.Contains(RollupConfigurationFields.ParentTriggerOnUpdate))
                return;

            var names = TriggerOnUpdateFields
                .ParseList(context.Target.GetAttributeValue<string>(RollupConfigurationFields.ParentTriggerOnUpdate))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var invalid = names.Where(n => !LogicalNamePattern.IsMatch(n)).ToList();

            if (invalid.Count > 0)
                throw Refuse(context, MessageCodes.ParentTriggersInvalidNames, string.Join(", ", invalid));

            var parentEntity = context.Target.GetAttributeValue<string>(RollupConfigurationFields.ParentEntity)
                ?? context.PreImage?.GetAttributeValue<string>(RollupConfigurationFields.ParentEntity);

            if (!string.IsNullOrWhiteSpace(parentEntity))
                CheckExistence(context, parentEntity!, names);

            var joined = TriggerOnUpdateFields.Join(names);

            context.Target[RollupConfigurationFields.ParentTriggerOnUpdate] = joined.Length == 0 ? null : joined;
        }

        private void CheckExistence(RollupConfigurationRuleContext context, string parentEntity, List<string> names)
        {
            var missing = new List<string>();

            foreach (var name in names)
            {
                try
                {
                    if (_metadata.GetField(context.Service, parentEntity, name) == null)
                        missing.Add(name);
                }
                catch (RollupException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    throw Refuse(context, MessageCodes.ParentTriggersEntityUnreadable, parentEntity, exception.Message);
                }
            }

            if (missing.Count > 0)
                throw Refuse(context, MessageCodes.ParentTriggersMissingFields, parentEntity, string.Join(", ", missing));
        }

        private static RollupException Refuse(RollupConfigurationRuleContext context, string code, params object?[] args)
        {
            var exception = RollupException.Create(code, args);

            context.Trace("Parent trigger fields rejected: " + exception.Message);

            return exception;
        }
    }
}
