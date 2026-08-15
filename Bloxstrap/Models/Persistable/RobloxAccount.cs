using System;
using System.Text.Json.Serialization;

namespace Bloxstrap.Models.Persistable
{
    public class RobloxAccount
    {
        public long Id { get; set; }
        public string Name { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string AvatarUrl { get; set; } = "";
        
        [JsonIgnore]
        public string Cookie { get; set; } = ""; 
        
        // Encrypted cookie string for saving to disk
        public string EncryptedCookie { get; set; } = "";
    }
}
