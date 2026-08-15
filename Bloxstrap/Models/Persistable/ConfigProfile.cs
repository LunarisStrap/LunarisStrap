using Bloxstrap.Enums;
using System.Collections.Generic;

namespace Bloxstrap.Models.Persistable
{
    public class ConfigProfile
    {
        public string Name { get; set; } = "New Profile";
        public Dictionary<string, object> FastFlags { get; set; } = new();
        public Theme Theme { get; set; } = Theme.Default;
        public string? SelectedCustomTheme { get; set; } = null;
    }
}
