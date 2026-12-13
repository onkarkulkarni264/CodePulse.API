using CodePulse.API.Data;
using CodePulse.API.Models.Domain;
using CodePulse.API.Models.DTO;
using CodePulse.API.Models.Enums;
using CodePulse.API.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace CodePulse.API.Repositories.Implementation
{
    public class BlogPostRepository : IBlogPostRepository
    {
        private readonly ApplicationDbContext _context;

        public BlogPostRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        private static DateTime NormalizeUtc(DateTime dateTime)
        {
            return dateTime.Kind switch
            {
                DateTimeKind.Utc => dateTime,
                DateTimeKind.Local => dateTime.ToUniversalTime(),
                _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
            };
        }

        private static BlogPostsDTO MapToDto(BlogPost blogPost, string? currentUserId = null, string? authorName = null)
        {
            return new BlogPostsDTO
            {
                Id = blogPost.Id,
                Title = blogPost.Title,
                Content = blogPost.Content,
                FeaturedImageURL = blogPost.FeaturedImageURL,
                Auther = authorName ?? string.Empty,
                AuthorId = blogPost.AuthorId,
                Status = blogPost.Status,
                RejectionReason = blogPost.RejectionReason,
                IsVisible = blogPost.IsVisible,
                URLHandle = blogPost.URLHandle,
                ShortDescription = blogPost.ShortDescription,
                PublishedDate = blogPost.PublishedDate,
                ViewCount = blogPost.ViewCount,
                LikesCount = blogPost.Likes?.Count ?? 0,
                CommentsCount = blogPost.Comments?.Count ?? 0,
                IsLikedByCurrentUser = !string.IsNullOrEmpty(currentUserId) &&
                    (blogPost.Likes?.Any(l => l.UserId == currentUserId) ?? false),
                Categories = blogPost.Categories?.Select(x => new CategoryDTO
                {
                    Id = x.Id,
                    Name = x.Name,
                    URLHandle = x.URLHandle
                }).ToList() ?? new List<CategoryDTO>()
            };
        }

        private IQueryable<BlogPostsDTO> ProjectToDto(IQueryable<BlogPost> query, string? currentUserId)
        {
            return query.Select(blogPost => new BlogPostsDTO
            {
                Id = blogPost.Id,
                Title = blogPost.Title,
                Content = blogPost.Content,
                FeaturedImageURL = blogPost.FeaturedImageURL,
                Auther = _context.AspNetUserProfiles
                    .Where(u => u.UserId == blogPost.AuthorId)
                    .Select(u => (u.FirstName + " " + u.LastName).Trim())
                    .FirstOrDefault() ?? string.Empty,
                AuthorId = blogPost.AuthorId,
                Status = blogPost.Status,
                RejectionReason = blogPost.RejectionReason,
                IsVisible = blogPost.IsVisible,
                URLHandle = blogPost.URLHandle,
                ShortDescription = blogPost.ShortDescription,
                PublishedDate = blogPost.PublishedDate,
                ViewCount = blogPost.ViewCount,
                LikesCount = blogPost.Likes.Count(),
                CommentsCount = blogPost.Comments.Count(),
                IsLikedByCurrentUser = !string.IsNullOrEmpty(currentUserId) &&
                    blogPost.Likes.Any(l => l.UserId == currentUserId),
                Categories = blogPost.Categories.Select(x => new CategoryDTO
                {
                    Id = x.Id,
                    Name = x.Name,
                    URLHandle = x.URLHandle
                }).ToList()
            });
        }

        private IQueryable<BlogPost> BuildFilteredQuery(
            string? searchText,
            string? categoryHandle,
            bool includeHidden,
            PostStatus? status = null,
            string? authorId = null)
        {
            var query = _context.BlogPosts.AsQueryable();

            if (!includeHidden)
            {
                query = query.Where(x => x.IsVisible && x.Status == PostStatus.Published);
            }

            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(authorId))
            {
                query = query.Where(x => x.AuthorId == authorId);
            }

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = $"%{searchText.Trim()}%";
                query = query.Where(x =>
                    EF.Functions.ILike(x.Title, pattern) ||
                    EF.Functions.ILike(x.ShortDescription, pattern));
            }

            if (!string.IsNullOrWhiteSpace(categoryHandle))
            {
                var handle = categoryHandle.Trim().ToLower();
                query = query.Where(x => x.Categories.Any(c => c.URLHandle.ToLower() == handle));
            }

            return query;
        }

        public async Task<BlogPostsDTO> createAsync(CreateBlogPostRequestDto request, string authorId, bool isAdmin = false)
        {
            var blogPost = new BlogPost
            {
                Title = request.Title,
                Content = request.Content,
                FeaturedImageURL = request.FeaturedImageURL,
                AuthorId = authorId,
                IsVisible = isAdmin ? request.IsVisible : true,
                URLHandle = request.URLHandle,
                ShortDescription = request.ShortDescription,
                PublishedDate = DateTime.UtcNow,
                Status = isAdmin
                    ? (request.IsVisible ? PostStatus.Published : PostStatus.Draft)
                    : PostStatus.PendingReview,
                UpdatedDate = DateTime.UtcNow,
                Categories = new List<Category>()
            };

            if (request.CategoryIds != null && request.CategoryIds.Any())
            {
                foreach (var categoryId in request.CategoryIds)
                {
                    var existingCategory = await _context.Categories.FindAsync(categoryId);
                    if (existingCategory != null)
                    {
                        blogPost.Categories.Add(existingCategory);
                    }
                }
            }

            await _context.BlogPosts.AddAsync(blogPost);
            await _context.SaveChangesAsync();
            var authorName = await _context.AspNetUserProfiles
                .Where(u => u.UserId == authorId)
                .Select(u => (u.FirstName + " " + u.LastName).Trim())
                .FirstOrDefaultAsync();
            return MapToDto(blogPost, authorId, authorName);
        }

        public async Task<IEnumerable<BlogPostsDTO>> getAllAsync(
            string? SearchText = null,
            string? SortBy = null,
            string? SortDirection = null,
            int? PageSize = 5,
            int? PageNumber = 1,
            string? categoryHandle = null,
            bool includeHidden = false,
            string? currentUserId = null,
            PostStatus? status = null,
            string? authorId = null)
        {
            var blogPosts = BuildFilteredQuery(SearchText, categoryHandle, includeHidden, status, authorId);

            var isAsc = string.Equals(SortDirection, "asc", StringComparison.OrdinalIgnoreCase);

            if (string.Equals(SortBy, "Title", StringComparison.OrdinalIgnoreCase))
            {
                blogPosts = isAsc ? blogPosts.OrderBy(x => x.Title) : blogPosts.OrderByDescending(x => x.Title);
            }
            else if (string.Equals(SortBy, "ShortDescription", StringComparison.OrdinalIgnoreCase))
            {
                blogPosts = isAsc ? blogPosts.OrderBy(x => x.ShortDescription) : blogPosts.OrderByDescending(x => x.ShortDescription);
            }
            else if (string.Equals(SortBy, "ViewCount", StringComparison.OrdinalIgnoreCase))
            {
                blogPosts = isAsc ? blogPosts.OrderBy(x => x.ViewCount) : blogPosts.OrderByDescending(x => x.ViewCount);
            }
            else if (string.Equals(SortBy, "PublishedDate", StringComparison.OrdinalIgnoreCase))
            {
                blogPosts = isAsc ? blogPosts.OrderBy(x => x.PublishedDate) : blogPosts.OrderByDescending(x => x.PublishedDate);
            }
            else
            {
                blogPosts = blogPosts.OrderByDescending(x => x.PublishedDate);
            }

            var pageSize = PageSize ?? 5;
            var pageNumber = PageNumber.HasValue && PageNumber.Value > 0 ? PageNumber.Value : 1;
            blogPosts = blogPosts.Skip((pageNumber - 1) * pageSize).Take(pageSize);

            return await ProjectToDto(blogPosts, currentUserId).ToListAsync();
        }

        public async Task<int?> GetCount(
            string? SearchText = null,
            string? categoryHandle = null,
            bool includeHidden = false,
            PostStatus? status = null,
            string? authorId = null)
        {
            var blogPosts = BuildFilteredQuery(SearchText, categoryHandle, includeHidden, status, authorId);
            return await blogPosts.CountAsync();
        }

        public async Task<BlogPost?> GetPostEntityAsync(Guid id)
        {
            return await _context.BlogPosts
                .Include(p => p.Categories)
                .Include(p => p.Likes)
                .Include(p => p.Comments)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<BlogPostsDTO?> GetByIdAsync(Guid id, string? currentUserId = null)
        {
            return await ProjectToDto(
                _context.BlogPosts.Where(c => c.Id == id),
                currentUserId
            ).FirstOrDefaultAsync();
        }

        public async Task<BlogPostsDTO?> GetByURLHandleAsync(string urlHandle, string? currentUserId = null)
        {
            return await ProjectToDto(
                _context.BlogPosts.Where(c => c.URLHandle == urlHandle),
                currentUserId
            ).FirstOrDefaultAsync();
        }

        public async Task<BlogPostsDTO?> UpdateBlogPosts(Guid id, UpdateBlogPostRequestDto request, bool isAdmin = false)
        {
            var existingBlogPost = await _context.BlogPosts
                .Include(x => x.Categories)
                .Include(x => x.Likes)
                .Include(x => x.Comments)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (existingBlogPost is null)
            {
                return null;
            }

            existingBlogPost.Title = request.Title;
            existingBlogPost.Content = request.Content;
            existingBlogPost.FeaturedImageURL = request.FeaturedImageURL;
            existingBlogPost.URLHandle = request.URLHandle;
            existingBlogPost.ShortDescription = request.ShortDescription;
            existingBlogPost.UpdatedDate = DateTime.UtcNow;
            if (isAdmin)
            {
                existingBlogPost.IsVisible = request.IsVisible;
                existingBlogPost.Status = request.IsVisible ? PostStatus.Published : PostStatus.Draft;
                if (request.IsVisible)
                {
                    existingBlogPost.RejectionReason = string.Empty;
                }
            }
            else if (existingBlogPost.Status == PostStatus.Published || existingBlogPost.Status == PostStatus.Rejected)
            {
                existingBlogPost.Status = PostStatus.PendingReview;
                existingBlogPost.RejectionReason = string.Empty;
            }

            existingBlogPost.Categories.Clear();
            foreach (var categoryId in request.CategoryIds)
            {
                var existingCategory = await _context.Categories.FindAsync(categoryId);
                if (existingCategory is not null)
                {
                    existingBlogPost.Categories.Add(existingCategory);
                }
            }

            await _context.SaveChangesAsync();
            var authorName = await _context.AspNetUserProfiles
                .Where(u => u.UserId == existingBlogPost.AuthorId)
                .Select(u => (u.FirstName + " " + u.LastName).Trim())
                .FirstOrDefaultAsync();
            return MapToDto(existingBlogPost, null, authorName);
        }

        public async Task<bool> DeleteBlogPostAsync(Guid id, string userId, bool isAdmin)
        {
            var existingBlogPost = await _context.BlogPosts.FirstOrDefaultAsync(p => p.Id == id);
            if (existingBlogPost is null)
                return false;

            if (!isAdmin && existingBlogPost.AuthorId != userId)
                return false;

            if (!isAdmin && existingBlogPost.Status == Models.Enums.PostStatus.Published)
                return false;

            _context.BlogPosts.Remove(existingBlogPost);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<BlogPostsDTO?>> DeleteBlogPost(Guid id)
        {
            var existingBlogPost = await _context.BlogPosts.FirstOrDefaultAsync(c => c.Id == id);
            if (existingBlogPost is null)
                return null!;

            _context.BlogPosts.Remove(existingBlogPost);
            await _context.SaveChangesAsync();

            var posts = await ProjectToDto(_context.BlogPosts.OrderByDescending(x => x.PublishedDate), null).ToListAsync();
            return posts.Cast<BlogPostsDTO?>().ToList();
        }

        public async Task<IEnumerable<BlogPostsDTO>> GetMyPostsAsync(string userId, int pageSize = 10, int pageNumber = 1)
        {
            var pageNum = pageNumber > 0 ? pageNumber : 1;
            var query = _context.BlogPosts
                .Where(p => p.AuthorId == userId)
                .OrderByDescending(p => p.UpdatedDate)
                .Skip((pageNum - 1) * pageSize)
                .Take(pageSize);

            return await ProjectToDto(query, userId).ToListAsync();
        }

        public async Task UpdatePostStatusAsync(BlogPost post)
        {
            _context.BlogPosts.Update(post);
            await _context.SaveChangesAsync();
        }

        public async Task<int?> IncrementViewCountAsync(Guid id)
        {
            var blogPost = await _context.BlogPosts.FirstOrDefaultAsync(x => x.Id == id);
            if (blogPost is null)
            {
                return null;
            }

            blogPost.ViewCount += 1;
            await _context.SaveChangesAsync();
            return blogPost.ViewCount;
        }

        public async Task<LikeResponseDTO?> ToggleLikeAsync(Guid blogPostId, string userId)
        {
            var postExists = await _context.BlogPosts.AnyAsync(x => x.Id == blogPostId);
            if (!postExists)
            {
                return null;
            }

            var existingLike = await _context.BlogPostLikes
                .FirstOrDefaultAsync(l => l.BlogPostId == blogPostId && l.UserId == userId);

            bool isLiked;
            if (existingLike is not null)
            {
                _context.BlogPostLikes.Remove(existingLike);
                isLiked = false;
            }
            else
            {
                await _context.BlogPostLikes.AddAsync(new BlogPostLike
                {
                    BlogPostId = blogPostId,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                });
                isLiked = true;
            }

            await _context.SaveChangesAsync();
            var likesCount = await _context.BlogPostLikes.CountAsync(l => l.BlogPostId == blogPostId);

            return new LikeResponseDTO
            {
                LikesCount = likesCount,
                IsLiked = isLiked
            };
        }

        public async Task<IEnumerable<BlogPostsDTO>> GetRelatedAsync(string urlHandle, int count = 3, string? currentUserId = null)
        {
            var currentPost = await _context.BlogPosts
                .Include(p => p.Categories)
                .FirstOrDefaultAsync(p => p.URLHandle == urlHandle);

            if (currentPost is null)
            {
                return Enumerable.Empty<BlogPostsDTO>();
            }

            var categoryIds = currentPost.Categories.Select(c => c.Id).ToList();
            if (!categoryIds.Any())
            {
                return Enumerable.Empty<BlogPostsDTO>();
            }

            var relatedQuery = _context.BlogPosts
                .Where(p => p.IsVisible && p.Status == PostStatus.Published && p.Id != currentPost.Id && p.Categories.Any(c => categoryIds.Contains(c.Id)))
                .OrderByDescending(p => p.PublishedDate)
                .Take(count);

            return await ProjectToDto(relatedQuery, currentUserId).ToListAsync();
        }

        public async Task<BlogPostStatsDTO> GetStatsAsync()
        {
            var totalPosts = await _context.BlogPosts.CountAsync();
            var publishedPosts = await _context.BlogPosts.CountAsync(p => p.IsVisible);
            var totalViews = await _context.BlogPosts.SumAsync(p => (int?)p.ViewCount) ?? 0;
            var totalLikes = await _context.BlogPostLikes.CountAsync();
            var totalComments = await _context.BlogPostComments.CountAsync();

            return new BlogPostStatsDTO
            {
                TotalPosts = totalPosts,
                PublishedPosts = publishedPosts,
                DraftPosts = totalPosts - publishedPosts,
                TotalViews = totalViews,
                TotalLikes = totalLikes,
                TotalComments = totalComments
            };
        }
    }
}
