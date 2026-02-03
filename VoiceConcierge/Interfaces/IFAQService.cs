using VoiceConcierge.Records;

namespace VoiceConcierge.Interfaces
{
    public interface IFAQService
    {
        Task<List<FAQ>> GetAllFAQs();
        Task<FAQ?> GetFAQById(int id);
        Task AddFAQ(FAQ faq);
        Task UpdateFAQ(FAQ faq);
        Task DeleteFAQ(int id);
        Task<FAQ?> GetFAQByQuestion(string question);
    }
}
