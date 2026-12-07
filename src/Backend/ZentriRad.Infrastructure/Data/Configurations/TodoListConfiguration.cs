using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ZentriRad.Infrastructure.Data.Configurations;

public class TodoListConfiguration : IEntityTypeConfiguration<TodoList>
{
    public void Configure(EntityTypeBuilder<TodoList> builder)
    {
        builder.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.OwnerId)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => x.OwnerId);

        builder.HasMany(x => x.Items)
            .WithOne(x => x.TodoList)
            .HasForeignKey(x => x.TodoListId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
