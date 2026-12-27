using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Recommendations_engine;
using Recommendation_engine.DTO;

namespace Recommendation_engine.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class AccountsController : ControllerBase
    {
        private readonly AppDbContext _context; // Empty. But every class still needs to access this.

        public AccountsController(AppDbContext context)
        {
            _context = context; // Fill the empty value with the one that is filled. Context is appdbcontext class that is now created with ctor.
        }

        [HttpGet("profile_preferences/{userid}")]
        public async Task<ActionResult<ProfilePrefs>> GetProfPrefs(string userid)
        {
            var prefs = await _context.Preferences
                .AsNoTracking()
                .Where(p => p.UserID == userid)
                .GroupBy(p => p.UserID)
                .Select(g => new ProfilePrefs
                {
                    UserId = g.Key,

                    AmountFavorite = g.Count(p => p.IsFavorite == true),

                    AmountLike = g.Count(p => p.IsLiked == true),

                    AmountDislike = g.Count(p => p.IsDisliked == true)
                })
                .FirstOrDefaultAsync();

            // If the user has no preference records, return an empty profile.
            if (prefs == null)
            {
                prefs = new ProfilePrefs
                {
                    UserId = userid,
                    AmountFavorite = 0,
                    AmountLike = 0,
                    AmountDislike = 0
                };
            }

            return Ok(prefs);
        }


        [HttpPut("updateprofile/{userid}")]
        public async Task<IActionResult> UpdateAccount(
            string userid,
            UpdateAccountDto dto)
        {
            var user = await _context.AppUsers
                .FirstOrDefaultAsync(u => u.UserId == userid);

            if (user == null)
                return NotFound("User not found.");

            if (dto.ProfileName != null)
                user.ProfileName = dto.ProfileName;

            if (dto.ProfileDescription != null)
                user.ProfileDescription = dto.ProfileDescription;

            if (dto.ProfilePicture != null)
                user.ProfilePicture = dto.ProfilePicture;

            if (dto.Email != null)
                user.Email = dto.Email;

            await _context.SaveChangesAsync();

            return Ok("Account updated successfully.");
        }
    }
}
