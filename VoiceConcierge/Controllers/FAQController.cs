using Microsoft.AspNetCore.Mvc;
using VoiceConcierge.Interfaces;
using VoiceConcierge.Records;

namespace VoiceConcierge.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class FAQController : ControllerBase
    {
        private readonly IFAQService _faqService;

        public FAQController(IFAQService faqService)
        {
            _faqService = faqService;
        }

        [HttpGet]
        public async Task<ActionResult<List<FAQ>>> GetAll()
        {
            return await _faqService.GetAllFAQs();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<FAQ>> GetById(int id)
        {
            var faq = await _faqService.GetFAQById(id);
            if (faq == null)
            {
                return NotFound();
            }
            return faq;
        }

        [HttpPost]
        public async Task<IActionResult> Create(FAQ faq)
        {
            await _faqService.AddFAQ(faq);
            return CreatedAtAction(nameof(GetById), new { id = faq.Id }, faq);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, FAQ faq)
        {
            if (id != faq.Id)
            {
                return BadRequest();
            }
            await _faqService.UpdateFAQ(faq);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _faqService.DeleteFAQ(id);
            return NoContent();
        }
    }
}
