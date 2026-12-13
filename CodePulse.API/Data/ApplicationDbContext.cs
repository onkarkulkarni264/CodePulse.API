using CodePulse.API.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace CodePulse.API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }
        public DbSet<BlogPost> BlogPosts { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<BlogImage> BlogImages { get; set; }
        public DbSet<BlogPostLike> BlogPostLikes { get; set; }
        public DbSet<BlogPostComment> BlogPostComments { get; set; }
        public DbSet<AspNetUserProfile> AspNetUserProfiles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // BlogPost configuration
            modelBuilder.Entity<BlogPost>(entity =>
            {
                entity.HasIndex(p => p.URLHandle).IsUnique();
                entity.HasIndex(p => p.AuthorId);
            });

            modelBuilder.Entity<BlogPostLike>(entity =>
            {
                entity.HasIndex(l => new { l.BlogPostId, l.UserId }).IsUnique();
                entity.HasOne(l => l.BlogPost)
                    .WithMany(p => p.Likes)
                    .HasForeignKey(l => l.BlogPostId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<BlogPostComment>(entity =>
            {
                entity.HasOne(c => c.BlogPost)
                    .WithMany(p => p.Comments)
                    .HasForeignKey(c => c.BlogPostId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // AspNetUserProfile configuration
            modelBuilder.Entity<AspNetUserProfile>(entity =>
            {
                entity.HasKey(p => p.UserId);
            });
        }
    }
}
