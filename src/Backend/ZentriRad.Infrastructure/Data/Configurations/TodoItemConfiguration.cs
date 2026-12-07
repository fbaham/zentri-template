using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ZentriRad.Infrastructure.Data.Configurations;

public class TodoItemConfiguration : IEntityTypeConfiguration<TodoItem>
{
    public void Configure(EntityTypeBuilder<TodoItem> builder)
    {
        builder.Property(x => x.Title)
            .HasMaxLength(300)
            .IsRequired();

        builder.HasIndex(x => x.TodoListId);
    }
}
