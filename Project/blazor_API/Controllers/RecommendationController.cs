using Microsoft.EntityFrameworkCore;
using Recommendation_engine.models.recommendations;
using Recommendations_engine;

namespace Recommendation_engine.Controllers
{
    public class RecommendationService
    {
        private readonly AppDbContext _context;

        public RecommendationService(AppDbContext context)
        {
            _context = context;
        }

        
    }
}
