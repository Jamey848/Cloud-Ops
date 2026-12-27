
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
    [ApiController] // This really just tells the program that this class is an API controller: and that standard api checks (like API responses) must be included. You therefore don't have to include any of the status-checking code yourself.
    [Route("api/[controller]")] // Define the API route. "Controller" is stripped away from your class name. So "GamesController" becomes "Games".
    public class GamesController : ControllerBase // ControllerBase provides functions like return Ok(object).
    {
        private readonly AppDbContext _context; // => Dependancy injection: AppDbContext.
        private readonly RecommendationService _recommendationService; // Also make it available to other methods in this class!!


        private class GameFeatureRow
        {
            public long AppId { get; set; }
            public int TagId { get; set; }
            public double NormalizedScore { get; set; }
        }

        private class GameGroup
        {
            public List<GameRecommendationDto> Games { get; set; }
                = new();

            // Sum of feature vectors belonging to this group.
            public Dictionary<int, double> FeatureSums { get; set; }
                = new();

            public void AddGame(
                GameRecommendationDto game,
                Dictionary<int, double> vector)
            {
                Games.Add(game);

                foreach (var feature in vector)
                {
                    if (FeatureSums.ContainsKey(feature.Key))
                        FeatureSums[feature.Key] += feature.Value;
                    else
                        FeatureSums[feature.Key] = feature.Value;
                }
            }
        }

        private class GroupAllocation
        {
            public GameGroup Group { get; set; }

            public int Count { get; set; }

            public double Remainder { get; set; }
        }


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
        public async Task<IActionResult> Get_Specific_Game(int id) // IActionResult because it could be a game object or a 404 not found.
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
        public async Task<ActionResult<DetailedGameDto>> GetGame(long appId) // Task = asynchronous.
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
                .AsQueryable(); // makes the result available as an IQueryable<T>
                                // IQueryable<T> = An IQueryable represents a query that can be built up before it is executed.

            // Search by name
            if (!string.IsNullOrWhiteSpace(request.Searchname))
            {
                query = query.Where(g =>
                    EF.Functions.ILike(g.Name, $"%{request.Searchname}%"));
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

            var games = await query
                .Include(g => g.GameGenres)
                .Include(g => g.GameTags)
                .Include(g => g.GameCategories)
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

            // Find the existing game preference
            var preference = await _context.Preferences
                .FirstOrDefaultAsync(p =>
                    p.AppID == dto.AppID &&
                    p.UserID == dto.UserID);

            // Create it if it doesn't exist
            if (preference == null)
            {
                preference = new Preferences
                {
                    AppID = dto.AppID,
                    UserID = dto.UserID
                };

                _context.Preferences.Add(preference);
            }

            // Calculate the previous interaction strength
            double oldStrength = CalculateFeedbackStrength(preference);

            // Apply the PATCH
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

            // Calculate the new interaction strength
            double newStrength = CalculateFeedbackStrength(preference);

            // Only distribute the difference! Otherwise you would be taking an old preference into account.
            double feedbackDelta = newStrength - oldStrength;

            // Only update the user vector if the feedback changed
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

                        // Distribute feedback across the game's tags. This is important because our game feature's normalized score doesn't always sum to 1. That's a problem because it would otherwise lose feedbackstrenght.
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

                            // Calculate the bounded preference score. Tanh is usefull here to calculate a score with deminishing returns. Your first 4 liked RPG games will sway this score heavily, but add another 20 and the added score is close to 0.
                            userTag.Score = Math.Tanh(userTag.RawScore / 2.0);
                        }
                    }
                }
            }

            // Save both changes together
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
        LIMIT 500;
        """;

            var connection = _context.Database.GetDbConnection();

            // Retrieve the top 500 personalized recommendations.

            var recommendations = (await connection
                .QueryAsync<GameRecommendationDto>(
                    sql,
                    new
                    {
                        UserId = userId,
                        MinimumSimilarity = 0.30
                    }))
                .ToList();

            if (recommendations.Count == 0)
                return Ok(recommendations);

            // Retrieve feature vectors for all 500 games.

            const string featureSql = """
        SELECT
            appid AS "AppId",
            tag_id AS "TagId",
            normalized_score AS "NormalizedScore"
        FROM game_features
        WHERE appid = ANY(@AppIds);
        """;

            var appIds = recommendations
                .Select(g => g.AppId)
                .ToArray();

            var features = await connection.QueryAsync<GameFeatureRow>(
                featureSql,
                new { AppIds = appIds });

            // Group features by game ID.

            var gameVectors = features
            .GroupBy(f => f.AppId)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(f => f.TagId)
                      .ToDictionary(
                          t => t.Key,
                          t => t.Sum(x => x.NormalizedScore)
                      )
            );

            // Group similar games together.

            var groups = new List<GameGroup>();

            const double similarityThreshold = 0.70;

            // Recommendations are already sorted by FinalScore DESC.

            foreach (var game in recommendations)
            {
                if (!gameVectors.TryGetValue(game.AppId, out var vector))
                    vector = new Dictionary<int, double>();

                GameGroup bestGroup = null;
                double bestSimilarity = similarityThreshold;

                foreach (var group in groups)
                {
                    double similarity = CalculateCosineSimilarity(
                        vector,
                        group.FeatureSums
                    );

                    if (similarity > bestSimilarity)
                    {
                        bestSimilarity = similarity;
                        bestGroup = group;
                    }
                }

                // If a sufficiently similar group exists, join it.
                if (bestGroup != null)
                {
                    bestGroup.AddGame(game, vector);
                }
                else
                {
                    // Otherwise, create a new group.
                    var newGroup = new GameGroup();
                    newGroup.AddGame(game, vector);

                    groups.Add(newGroup);
                }
            }

            // Allocate 100 recommendation slots proportionally
            // according to each group's share of the 500 games.

            int targetCount = Math.Min(100, recommendations.Count);

            var allocations = groups.Select(group =>
            {
                double exactAllocation =
                    (double)group.Games.Count / recommendations.Count
                    * targetCount;

                return new GroupAllocation
                {
                    Group = group,
                    Count = (int)Math.Floor(exactAllocation),
                    Remainder = exactAllocation - Math.Floor(exactAllocation)
                };
            }).ToList();

            // Distribute remaining slots using the largest remainders.

            int remainingSlots = targetCount -
                allocations.Sum(a => a.Count);

            foreach (var allocation in allocations
                .OrderByDescending(a => a.Remainder)
                .Take(remainingSlots))
            {
                allocation.Count++;
            }

            // Select the highest-scoring games from each group.

            var finalRecommendations = allocations
                .SelectMany(a => a.Group.Games
                    .OrderByDescending(g => g.FinalScore)
                    .Take(a.Count))
                .OrderByDescending(g => g.FinalScore)
                .ToList();

            return Ok(finalRecommendations);
        }


        private static double CalculateCosineSimilarity(
            Dictionary<int, double> vectorA,
            Dictionary<int, double> vectorB)
        {
            double dotProduct = 0;
            double magnitudeA = 0;
            double magnitudeB = 0;

            foreach (var value in vectorA.Values)
                magnitudeA += value * value;

            foreach (var value in vectorB.Values)
                magnitudeB += value * value;

            foreach (var feature in vectorA)
            {
                if (vectorB.TryGetValue(feature.Key, out double valueB))
                {
                    dotProduct += feature.Value * valueB;
                }
            }

            double denominator =
                Math.Sqrt(magnitudeA) * Math.Sqrt(magnitudeB);

            if (denominator == 0)
                return 0;

            return dotProduct / denominator;
        }


    }
}
