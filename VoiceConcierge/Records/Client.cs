using System.ComponentModel.DataAnnotations.Schema;

namespace VoiceConcierge.Records
{
    [Table("Clients")]
    public class Client
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
    }
}
