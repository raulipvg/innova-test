using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Persistence;

public sealed class HelpdeskDbContext(DbContextOptions<HelpdeskDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.ToTable("Users");
        user.HasKey(value => value.Id);
        user.Property(value => value.Id).ValueGeneratedNever();
        user.Property(value => value.Subject).HasMaxLength(256).IsRequired().UseCollation("Latin1_General_100_BIN2");
        user.Property(value => value.Email).HasMaxLength(320);
        user.Property(value => value.DisplayName).HasMaxLength(120);
        user.HasIndex(value => value.Subject).IsUnique().HasDatabaseName("UX_Users_Subject");

        var ticket = modelBuilder.Entity<Ticket>();
        ticket.ToTable("Tickets", table =>
        {
            table.HasCheckConstraint("CK_Tickets_Priority", "[Priority] IN ('Low','Medium','High','Critical')");
            table.HasCheckConstraint("CK_Tickets_Status", "[Status] IN ('Open','InProgress','Resolved','Closed')");
            table.HasCheckConstraint("CK_Tickets_Title_Length", "LEN(LTRIM(RTRIM([Title]))) BETWEEN 5 AND 120");
            table.HasCheckConstraint("CK_Tickets_Description_Length", "LEN(LTRIM(RTRIM([Description]))) BETWEEN 10 AND 2000");
        });
        ticket.HasKey(value => value.Id);
        ticket.Property(value => value.Id).ValueGeneratedNever();
        ticket.Property(value => value.Title).HasMaxLength(120).IsRequired().UseCollation("Latin1_General_100_CI_AS");
        ticket.Property(value => value.Description).HasMaxLength(2000).IsRequired().UseCollation("Latin1_General_100_CI_AS");
        ticket.Property<string>("DescriptionPrefix")
            .HasComputedColumnSql("CONVERT(nvarchar(200), LEFT([Description], 200)) COLLATE Latin1_General_100_CI_AS", stored: true);
        ticket.Property(value => value.Priority).HasConversion<string>().HasMaxLength(10).IsRequired();
        ticket.Property(value => value.Status).HasConversion<string>().HasMaxLength(12).IsRequired();
        ticket.Property(value => value.CreatedAt).HasColumnType("datetimeoffset(3)").IsRequired();
        ticket.Property(value => value.UpdatedAt).HasColumnType("datetimeoffset(3)").IsRequired();
        ticket.Property(value => value.CreatedBy).IsRequired();
        ticket.HasOne(value => value.Creator)
            .WithMany()
            .HasForeignKey(value => value.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Tickets_Users_CreatedBy");
        ticket.HasIndex(value => value.Title).HasDatabaseName("IX_Tickets_Title");
        ticket.HasIndex("DescriptionPrefix").HasDatabaseName("IX_Tickets_DescriptionPrefix");

        var comment = modelBuilder.Entity<Comment>();
        comment.ToTable("Comments", table =>
        {
            table.HasCheckConstraint("CK_Comments_Text_Length", "LEN(LTRIM(RTRIM([CommentText]))) BETWEEN 2 AND 1000");
        });
        comment.HasKey(value => value.Id);
        comment.Property(value => value.Id).ValueGeneratedNever();
        comment.Property(value => value.Text).HasColumnName("CommentText").HasMaxLength(1000).IsRequired();
        comment.Property(value => value.CreatedAt).HasColumnType("datetimeoffset(3)").IsRequired();
        comment.Property(value => value.CreatedBy).IsRequired();
        comment.HasOne(value => value.Ticket)
            .WithMany(value => value.Comments)
            .HasForeignKey(value => value.TicketId)
            .OnDelete(DeleteBehavior.Restrict);
        comment.HasOne(value => value.Creator)
            .WithMany()
            .HasForeignKey(value => value.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Comments_Users_CreatedBy");
        comment.HasIndex(value => new { value.TicketId, value.CreatedAt, value.Id })
            .HasDatabaseName("IX_Comments_TicketId_CreatedAt_Id");
    }
}
