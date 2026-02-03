using Microsoft.EntityFrameworkCore;
using VoiceConcierge.Data;
using VoiceConcierge.Interfaces;
using VoiceConcierge.Records;

namespace VoiceConcierge.Services
{
    public class FAQService : IFAQService
    {
        // Implement FAQ related business logic here
        private AppDbContext _context;
        public FAQService(AppDbContext context)
        {
            _context = context;
        }

        // Get all FAQs from the data source
        public async Task<List<FAQ>> GetAllFAQs()
        {
            // Placeholder implementation
            return await _context.FAQs.ToListAsync();
        }

        // Get a specific FAQ by ID
        public async Task<FAQ?> GetFAQById(int id)
        {
            // Placeholder implementation
            return await _context.FAQs.FindAsync(id);
        }

        // Add a new FAQ
        public async Task AddFAQ(FAQ faq)
        {
            // Placeholder implementation
            await _context.FAQs.AddAsync(faq);
            await _context.SaveChangesAsync();
        }

        // Update an existing FAQ
        public async Task UpdateFAQ(FAQ faq)
        {
            // Placeholder implementation
            _context.FAQs.Update(faq);
            await _context.SaveChangesAsync();
        }

        // Delete an FAQ by ID
        public async Task DeleteFAQ(int id) {
            // Placeholder implementation
            var faq = await _context.FAQs.FindAsync(id);
            if (faq != null)
            {
                _context.FAQs.Remove(faq);
                await _context.SaveChangesAsync();
            }
        }

        // Get FAQ by answering a question
        public async Task<FAQ?> GetFAQByQuestion(string question)
        {
            // Simple implementation: find the first FAQ that contains the question text
            return await _context.FAQs
                .FirstOrDefaultAsync(faq => faq.Question != null && faq.Question.Contains(question, StringComparison.OrdinalIgnoreCase));
        }

    }
}
