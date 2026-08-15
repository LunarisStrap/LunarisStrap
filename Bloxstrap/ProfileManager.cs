using Bloxstrap.Models.Persistable;
using System.Collections.Generic;

namespace Bloxstrap
{
    public class ProfileManager : JsonManager<List<ConfigProfile>>
    {
        public override string ClassName => nameof(ProfileManager);
        public override string LOG_IDENT_CLASS => ClassName;
        public override string FileLocation => System.IO.Path.Combine(Paths.Base, "Profiles.json");
    }
}
