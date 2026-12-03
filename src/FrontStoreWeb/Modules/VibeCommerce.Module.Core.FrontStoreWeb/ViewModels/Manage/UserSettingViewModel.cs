using System.Collections.Generic;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

public class UserSettingViewModel
{
    public UserSettingViewModel()
    {
        UserSettings = [];
        SettingDefinitions = [];
    }

    public Dictionary<string, SettingDefinition> SettingDefinitions { get; set; }
    public Dictionary<string, string> UserSettings { get; set; }
}
