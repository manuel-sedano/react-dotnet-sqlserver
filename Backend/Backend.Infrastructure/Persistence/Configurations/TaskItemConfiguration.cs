using Backend.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Task", "dbo");
        builder.HasKey(task => task.Id);
        builder.Property(task => task.Id).ValueGeneratedOnAdd();
        builder.Property(task => task.Title).HasMaxLength(200).IsRequired();
        builder.Property(task => task.IsCompleted).IsRequired();
        builder.Property(task => task.SortOrder).IsRequired();
        builder.Property(task => task.RowVersion).IsRowVersion();
        builder.HasIndex(task => new { task.SortOrder, task.Id });
    }
}
