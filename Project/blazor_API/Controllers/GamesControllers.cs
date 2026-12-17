
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Recommendation_engine;
using Recommendation_engine.Controllers;
using Recommendation_engine.DTO;
using System.Security.Claims;

namespace Recommendations_engine
{
    [ApiController]
    [Route("api/[controller]")]
    public class GamesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly RecommendationService _recommendationService;

        public GamesController(
            AppDbContext context,
            RecommendationService recommendationService)
        {
            _context = context;
            _recommendationService = recommendationService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<game_card>>> GetGames()
        // IEnumerable = Like a list, only it doesn't care HOW your data was stored. Could be from a list, array, whatever.
        // ActionResult = Means returning either http response (400, 404, ...) or the actual data.
        // Task = Make it asynchronous
        {
            var games = await _context.Games
                .AsNoTracking() // Don't bother tracking any changes, because we are just retrieving their information.
                .Take(100)
                .Select(g => new game_card
                {
                    Appid = g.Appid,
                    Name = g.Name,
                    Release_date = g.Release_date,
                    Header_image = g.Header_image // Ensure property names match your database entity
                })
                .ToListAsync(); // = Execute the query and return to list.

            return Ok(games); // Return data if 200, otherwise return request response.
        }

        [HttpGet("{appid:int}")]
        public async Task<ActionResult<game>> GetGame(int appid)
        {
            var game = await _context.Games
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Appid == appid);

            if (game is null)
            {
                return NotFound();
            }

            return Ok(game);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get_Specific_Game(int id)
        {
            // 1. Grab the connection directly from your existing EF context
            using var connection = _context.Database.GetDbConnection();

            // 2. Write your pure SQL
            string sql = "SELECT appid, name FROM games_table WHERE appid = @Id";

            // 3. Run it with Dapper (using dynamic so you don't need a class)
            var game = await connection.QueryFirstOrDefaultAsync<dynamic>(sql, new { Id = id });

            if (game == null)
            {
                return NotFound();
            }

            return Ok(game);
        }

        [HttpGet("details/{appId:long}")]
        public async Task<ActionResult<DetailedGameDto>> GetGame(long appId)
        {
            var dto = await _context.Games
                .AsNoTracking()
                .Where(g => g.Appid == appId)
                .Select(game => new DetailedGameDto
                {
                    AppId = game.Appid,
                    Name = game.Name,
                    ReleaseDate = game.Release_date,
                    RequiredAge = game.Required_age,
                    DlcCount = game.Dlc_count,
                    ShortDescription = game.Description,
                    HeaderImage = game.Header_image,

                    Windows = game.Windows,
                    Mac = game.Mac,
                    Linux = game.Linux,

                    Achievements = game.Achievements,
                    Recommendations = game.Recommendations,
                    Notes = game.Notes,
                    Developers = game.Developers,
                    Publishers = game.Publishers,
                    CompositeScore = game.Score,

                    Genres = game.GameGenres
                        .Where(x => x.Linked_genre != null)
                        .Select(x => x.Linked_genre.GenreName!)
                        .ToList(),

                    Tags = game.GameTags
                        .Where(x => x.Linked_tag != null)
                        .Select(x => x.Linked_tag.TagName!)
                        .ToList(),

                    Categories = game.GameCategories
                        .Where(x => x.Linked_category != null)
                        .Select(x => x.Linked_category.CategorieName!)
                        .ToList(),

                    Screenshots = game.Screenshots
                        .Where(x => x.ScreenshotUrl != null)
                        .Select(x => x.ScreenshotUrl!)
                        .ToList(),

                    PopDTO = game.Popularity == null ? null : new Game_popularity
                    {
                        Url = game.Popularity.Url,
                        PlayerPeak = game.Popularity.PlayersAllTimePeak,
                        Reviews = game.Popularity.ReviewsTotal,
                        Pos_percent = game.Popularity.ReviewsPositivePercent,
                        Summary = game.Popularity.ReviewsSummary
                    },

                    PriceDTO = game.Price == null ? null : new Game_price
                    {
                        InitialPrice = game.Price.InitialPrice,
                        FinalPrice = game.Price.FinalPrice,
                        Discount = game.Price.Discount,
                        UpdatedAt = game.Price.UpdatedAt
                    }
                })
                .FirstOrDefaultAsync();

            if (dto == null)
                return NotFound();

            return Ok(dto);
        }

        [HttpPost("Filter")]
        public async Task<IActionResult> GetMetadata(
        [FromBody] Expl_FilterRequest request)
        {
            var query = _context.Games
                .AsNoTracking()
                .AsQueryable();

            // Search by name
            if (!string.IsNullOrWhiteSpace(request.Searchname))
            {
                query = query.Where(g =>
                    g.Name.Contains(request.Searchname));
            }

            // Filter by AppID
            if (request.AppID.HasValue)
            {
                query = query.Where(g =>
                    g.Appid == request.AppID.Value);
            }

            // Filter by genres
            if (request.GenreIds.Count > 0)
            {
                query = query.Where(g =>
                    g.GameGenres.Any(gg =>
                        gg.GenreId != null &&
                        request.GenreIds.Contains(gg.GenreId)));
            }

            // Filter by categories
            if (request.CategoryIds.Count > 0)
            {
                query = query.Where(g =>
                    g.GameCategories.Any(gc =>
                        gc.CategorieId != null &&
                        request.CategoryIds.Contains(gc.CategorieId)));
            }

            // Filter by tags
            if (request.TagIds.Count > 0)
            {
                query = query.Where(g =>
                    g.GameTags.Any(gt =>
                        gt.TagId.HasValue &&
                        request.TagIds.Contains(gt.TagId.Value)));
            }

            // Filter by minimum price
            if (request.MinPrice.HasValue)
            {
                query = query.Where(g =>
                    g.Price != null &&
                    g.Price.FinalPrice >= request.MinPrice.Value);
            }

            var games = await query
                .Include(g => g.GameGenres)
                .Include(g => g.GameTags)
                .Include(g => g.GameCategories)
                .Include(g => g.Popularity)
                .Include(g => g.Price)
                .AsSplitQuery()
                .ToListAsync();

            List<game_card> gc_list = games.Select(g => new game_card
            {
                Appid = g.Appid,
                Name = g.Name,
                Release_date = g.Release_date,
                Header_image = g.Header_image
            }).Take(1000).ToList();

            return Ok(gc_list);
        }

        [HttpPatch("UpdatePreference")]
        public async Task<IActionResult> UpdatePreference([FromBody] UpdatePreference dto)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // 1. Find the existing game preference
            var preference = await _context.Preferences
                .FirstOrDefaultAsync(p =>
                    p.AppID == dto.AppID &&
                    p.UserID == dto.UserID);

            // 2. Create it if it doesn't exist
            if (preference == null)
            {
                preference = new Preferences
                {
                    AppID = dto.AppID,
                    UserID = dto.UserID
                };

                _context.Preferences.Add(preference);
            }

            // 3. Calculate the previous interaction strength
            double oldStrength = CalculateFeedbackStrength(preference);

            // 4. Apply the PATCH
            if (dto.IsLiked.HasValue)
                preference.IsLiked = dto.IsLiked.Value;

            if (dto.IsDisliked.HasValue)
                preference.IsDisliked = dto.IsDisliked.Value;

            if (dto.IsFavorite.HasValue)
                preference.IsFavorite = dto.IsFavorite.Value;

            if (dto.IsRefunded.HasValue)
                preference.IsRefunded = dto.IsRefunded.Value;

            if (dto.IsReviewed.HasValue)
                preference.IsReviewed = dto.IsReviewed.Value;

            if (dto.IsHidden.HasValue)
                preference.IsHidden = dto.IsHidden.Value;

            if (dto.IsWishlisted.HasValue)
                preference.IsWishlisted = dto.IsWishlisted.Value;

            if (dto.HoursPlayed.HasValue)
                preference.HoursPlayed = dto.HoursPlayed.Value;

            // 5. Calculate the new interaction strength
            double newStrength = CalculateFeedbackStrength(preference);

            // Only distribute the difference!
            double feedbackDelta = newStrength - oldStrength;

            // 6. Only update the user vector if the feedback changed
            if (feedbackDelta != 0)
            {
                // Retrieve this game's feature vector
                var gameFeatures = await _context.GameFeature
                    .Where(f => f.AppId == dto.AppID)
                    .ToListAsync();

                if (gameFeatures.Count > 0)
                {
                    // Sum the stored feature weights
                    double totalWeight = gameFeatures.Sum(
                        f => (double)f.NormalizedScore
                    );

                    if (totalWeight > 0)
                    {
                        var tagIds = gameFeatures
                            .Select(f => f.TagId)
                            .ToList();

                        // Retrieve existing user tag preferences
                        var userTagPreferences = await _context.UserPreferences
                            .Where(p =>
                                p.UserID == dto.UserID &&
                                tagIds.Contains(p.TagID))
                            .ToDictionaryAsync(p => p.TagID);

                        // 7. Distribute feedback across the game's tags
                        foreach (var feature in gameFeatures)
                        {
                            double normalizedWeight =
                                (double)feature.NormalizedScore / totalWeight;

                            double tagDelta = feedbackDelta * normalizedWeight;

                            // Update existing tag preference
                            if (userTagPreferences.TryGetValue(
                                feature.TagId, out var userTag))
                            {
                                userTag.RawScore += tagDelta;
                            }
                            else
                            {
                                // Create a new tag preference
                                userTag = new UTG
                                {
                                    UserID = dto.UserID,
                                    TagID = feature.TagId,
                                    RawScore = tagDelta
                                };

                                _context.UserPreferences.Add(userTag);
                            }

                            // 8. Calculate the bounded preference score
                            userTag.Score = Math.Tanh(userTag.RawScore / 2.0);
                        }
                    }
                }
            }

            // 9. Save both changes together
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return Ok(preference);
        }

        private static double CalculateFeedbackStrength(Preferences preference)
        {
            double strength = 0.0;

            if (preference.IsLiked == true)
                strength += 0.5;

            if (preference.IsFavorite == true)
                strength += 1.0;

            if (preference.IsWishlisted == true)
                strength += 0.3;

            if (preference.IsReviewed == true)
                strength += 0.1;

            if (preference.IsDisliked == true)
                strength -= 1.0;

            if (preference.IsHidden == true)
                strength -= 0.8;

            if (preference.IsRefunded == true)
                strength -= 0.3;

            return strength;
        }

        [HttpGet("Preferences/{userId}")]
        public async Task<IActionResult> GetUserPreferences(string userId)
        {
            var preferences = await _context.Preferences
                .AsNoTracking()
                .Where(p => p.UserID == userId)
                .Select(p => new UpdatePreference
                {
                    AppID = p.AppID,
                    UserID = p.UserID,
                    IsLiked = p.IsLiked,
                    IsDisliked = p.IsDisliked,
                    IsFavorite = p.IsFavorite,
                    IsRefunded = p.IsRefunded,
                    IsReviewed = p.IsReviewed,
                    IsHidden = p.IsHidden,
                    IsWishlisted = p.IsWishlisted
                })
                .ToListAsync();

            return Ok(preferences);
        }

        [HttpGet("Recommendations")]
        public async Task<ActionResult<List<GameRecommendationDto>>> GetRecommendations(
            [FromQuery] string userId)
        {
            // Get the authenticated user's ID

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            const string sql = """
                WITH user_vector AS (
                    SELECT tag_id, score
                    FROM user_tag_preferences
                    WHERE user_id = @UserId
                      AND ABS(score) > 0.000000000001
                ),

                user_norm AS (
                    SELECT SQRT(SUM(score * score)) AS magnitude
                    FROM user_vector
                ),

                game_norms AS (
                    SELECT
                        appid,
                        SQRT(SUM(normalized_score * normalized_score)) AS magnitude
                    FROM game_features
                    GROUP BY appid
                ),

                dot_products AS (
                    SELECT
                        gf.appid,
                        SUM(uv.score * gf.normalized_score) AS dot_product
                    FROM game_features gf
                    JOIN user_vector uv
                        ON uv.tag_id = gf.tag_id
                    GROUP BY gf.appid
                ),

                similarities AS (
                    SELECT
                        dp.appid,
                        dp.dot_product /
                        NULLIF(un.magnitude * gn.magnitude, 0)
                            AS cosine_similarity
                    FROM dot_products dp
                    CROSS JOIN user_norm un
                    JOIN game_norms gn
                        ON gn.appid = dp.appid
                    WHERE un.magnitude > 0
                )

                SELECT
                    g.appid AS "AppId",
                    g.name AS "Name",
                    g.header_image AS "HeaderImage",
                    s.cosine_similarity AS "CosineSimilarity",
                    g.composite_score AS "CompositeScore",

                    (
                        0.8 * s.cosine_similarity +
                        0.2 * g.composite_score
                    ) AS "FinalScore"

                FROM similarities s
                JOIN games g
                    ON g.appid = s.appid

                WHERE s.cosine_similarity >= @MinimumSimilarity

                  AND NOT EXISTS (
                      SELECT 1
                      FROM preferences p
                      WHERE p.app_id = g.appid
                        AND p.user_id = @UserId
                  )

                ORDER BY "FinalScore" DESC
                LIMIT 60;
                """;

            var connection = _context.Database.GetDbConnection();

            var recommendations = await connection.QueryAsync<GameRecommendationDto>(
                sql,
                new
                {
                    UserId = userId,
                    MinimumSimilarity = 0.30
                });

            return Ok(recommendations.ToList());
        }
    }
}
