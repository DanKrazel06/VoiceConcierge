using System.ComponentModel.DataAnnotations.Schema;

namespace VoiceConcierge.Records
{
    [Table("FAQs")]
    public class FAQ
    {
        public int Id { get; set; }
        public string? Question { get; set; }
        public string? Answer { get; set; }
    }
}
