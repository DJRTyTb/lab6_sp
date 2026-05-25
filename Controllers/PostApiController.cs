using GreenSwampApp.Data;
using GreenSwampApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace GreenSwampApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public partial class PostApiController(ApplicationDbContext context) : ControllerBase
    {
        public class CreatePostRequest
        {
            public string Content { get; set; } = "";
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Content))
                return BadRequest("Content cannot be empty.");

            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!long.TryParse(userIdString, out var userId))
                return Unauthorized();

            var hashtags = ExtractHashtags(request.Content);
            var highlightedContent = MyRegex().Replace(request.Content, "<span class=\"text-swamp-600 hover:text-swamp-800 hover:underline cursor-pointer\">$1</span>");

            var post = new Post
            {
                UserId = userId,
                Content = highlightedContent,
                MediaUrl = string.Empty,
                MediaType = string.Empty,
                CreatedAt = DateTime.UtcNow
            };

            context.Posts.Add(post);
            await context.SaveChangesAsync();

            foreach (var tagStr in hashtags)
            {
                var tag = await context.Tags.FirstOrDefaultAsync(t => t.Name.ToLower().Equals(tagStr.ToLower()));
                if (tag == null)
                {
                    tag = new Tag { Name = tagStr, CreatedAt = DateTime.UtcNow };
                    context.Tags.Add(tag);
                    await context.SaveChangesAsync();
                }

                context.PostTags.Add(new PostTag
                {
                    PostId = post.PostId,
                    TagId = tag.TagId
                });
            }

            if (hashtags.Count != 0) await context.SaveChangesAsync();

            return Ok(new { success = true, postId = post.PostId });
        }

        public class CreateInteractionRequest
        {
            public long PostId { get; set; }
            public required string InteractionType { get; set; } // 'reribb', 'comment'
            public string? CommentContent { get; set; }
        }

        [HttpPost("interaction")]
        [Authorize]
        public async Task<IActionResult> AddInteraction([FromBody] CreateInteractionRequest request)
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!long.TryParse(userIdString, out var userId))
                return Unauthorized();

            var interaction = new Interaction
            {
                UserId = userId,
                PostId = request.PostId,
                InteractionType = request.InteractionType,
                CommentContent = request.CommentContent ?? string.Empty,
                CreatedAt = DateTime.UtcNow
            };

            context.Interactions.Add(interaction);
            await context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        private static List<string> ExtractHashtags(string content) => [.. MyRegex().Matches(content).Select(m => m.Value[1..]).Distinct()];

        [GeneratedRegex(@"(#\w+)")]
        private static partial Regex MyRegex();
    }
}
