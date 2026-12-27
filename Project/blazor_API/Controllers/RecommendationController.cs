using Microsoft.EntityFrameworkCore;
using Recommendation_engine.models.recommendations;
using Recommendations_engine;

namespace Recommendation_engine.Controllers
{
    public class RecommendationService // Was supposed to be then endpoint for recommendations, got moved to games controller instead.
    {
        private readonly AppDbContext _context;

        public RecommendationService(AppDbContext context)
        {
            _context = context;
        }

        
    }
}
