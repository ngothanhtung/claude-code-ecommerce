using System;
using System.Collections.Generic;
using System.Reflection;

namespace SimplCommerce.Infrastructure.Modules
{
    public class ModuleInfo
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public bool IsBundledWithHost { get; set; }

        public Version Version { get; set; }

        public Assembly Assembly { get; set; }

        /// <summary>Core, BackOffice or FrontStore (from the module's embedded module.json).</summary>
        public ModuleKind Kind { get; set; } = ModuleKind.Core;

        /// <summary>Ids of the modules this module needs (from the module's embedded module.json).</summary>
        public IList<string> DependsOn { get; set; } = new List<string>();
    }

    public enum ModuleKind
    {
        Core,
        BackOffice,
        FrontStore
    }
}
