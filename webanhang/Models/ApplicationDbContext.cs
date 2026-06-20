using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace webanhang.Models
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        

        public DbSet<Order> Orders { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Voucher> Vouchers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Existing configurations … (keep original content)
            // Apply ChatMessage configuration
            modelBuilder.ApplyConfiguration(new ChatMessageConfiguration());

            // Configure Message entity (nhắn tin buyer <-> seller)
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany()
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Order)
                .WithMany()
                .HasForeignKey(m => m.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Message>()
                .Property(m => m.Content)
                .HasMaxLength(2000)
                .IsRequired();

            // Configure Product entity
            modelBuilder.Entity<Product>()
                .Property(p => p.Price)
                .HasColumnType("numeric(18,2)");

            // Configure Product-Category relationship
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Product-ProductImage relationship
            modelBuilder.Entity<ProductImage>()
                .HasOne(pi => pi.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(pi => pi.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Product-Review relationship
            modelBuilder.Entity<Review>()
                .HasOne(r => r.Product)
                .WithMany(p => p.Reviews)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // Seed initial data
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Điện thoại" },
                new Category { Id = 2, Name = "Laptop" },
                new Category { Id = 3, Name = "Phụ kiện" }
            );

            // Seed sample products
            modelBuilder.Entity<Product>().HasData(
                new Product
                {
                    Id = 1,
                    Name = "iPhone 15 Pro Max",
                    Price = 35000000,
                    Description = "iPhone 15 Pro Max 256GB - Titanium tự nhiên, camera siêu sắc nét, hiệu năng đỉnh cao với chip A17 Pro.",
                    CategoryId = 1,
                    ImageUrl = "https://images.unsplash.com/photo-1695048133142-1a20484d2569?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>
                    {
                        "https://images.unsplash.com/photo-1695048132845-eec32b904df9?q=80&w=800&auto=format&fit=crop",
                        "https://images.unsplash.com/photo-1695048065096-7c6031f7ccbc?q=80&w=800&auto=format&fit=crop"
                    }
                },
                new Product
                {
                    Id = 2,
                    Name = "MacBook Pro M3 Max",
                    Price = 45000000,
                    Description = "MacBook Pro 14 inch chip M3 Max - Sức mạnh xử lý đỉnh cao, thời lượng pin lên đến 22 giờ.",
                    CategoryId = 2,
                    ImageUrl = "https://images.unsplash.com/photo-1517336714731-489689fd1ca8?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>
                    {
                        "https://images.unsplash.com/photo-1611186871348-b1ce696e52c9?q=80&w=800&auto=format&fit=crop"
                    }
                },
                new Product
                {
                    Id = 3,
                    Name = "AirPods Pro 2 USB-C",
                    Price = 6500000,
                    Description = "AirPods Pro thế hệ thứ 2 bản nâng cấp cổng sạc USB-C. Khả năng chống ồn chủ động tốt gấp đôi.",
                    CategoryId = 3,
                    ImageUrl = "https://images.unsplash.com/photo-1588444839799-eb6cd27e3e26?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>
                    {
                        "https://images.unsplash.com/photo-1600294037681-c80b4cb5b434?q=80&w=800&auto=format&fit=crop"
                    }
                },
                new Product
                {
                    Id = 4,
                    Name = "Samsung Galaxy S24 Ultra",
                    Price = 28990000,
                    Description = "Galaxy S24 Ultra với bút S Pen, camera 200MP, màn hình Dynamic AMOLED 2X 6.8 inch.",
                    CategoryId = 1,
                    ImageUrl = "https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>
                    {
                        "https://images.unsplash.com/photo-1610945415295-d9bbf067e59c?q=80&w=800&auto=format&fit=crop"
                    }
                },
                new Product
                {
                    Id = 5,
                    Name = "Dell XPS 15 OLED",
                    Price = 38500000,
                    Description = "Laptop Dell XPS 15 màn hình OLED 3.5K, Intel Core i7 thế hệ mới, RAM 32GB, SSD 1TB.",
                    CategoryId = 2,
                    ImageUrl = "https://images.unsplash.com/photo-1593642632823-8f785ba67e45?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>()
                },
                new Product
                {
                    Id = 6,
                    Name = "Apple Watch Ultra 2",
                    Price = 18990000,
                    Description = "Apple Watch Ultra 2 vỏ titan, màn hình sáng nhất, pin 36 giờ, chống nước WR100.",
                    CategoryId = 3,
                    ImageUrl = "https://images.unsplash.com/photo-1434493789847-2f02dc6ca35d?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>()
                },
                new Product
                {
                    Id = 7,
                    Name = "iPad Pro M4 13 inch",
                    Price = 32990000,
                    Description = "iPad Pro 13 inch chip M4, màn hình Ultra Retina XDR tandem OLED, hỗ trợ Apple Pencil Pro.",
                    CategoryId = 2,
                    ImageUrl = "https://images.unsplash.com/photo-1544244015-0df4b3ffc6b0?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>()
                },
                new Product
                {
                    Id = 8,
                    Name = "Sony WH-1000XM5",
                    Price = 7490000,
                    Description = "Tai nghe chống ồn hàng đầu Sony WH-1000XM5 — âm thanh Hi-Res, pin 30 giờ.",
                    CategoryId = 3,
                    ImageUrl = "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?q=80&w=800&auto=format&fit=crop",
                    AlternativeImages = new List<string>()
                }
            );
        }
    }
}
