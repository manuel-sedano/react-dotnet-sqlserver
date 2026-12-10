using Backend.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

/// <summary>Maps durable task state, ordering and concurrency metadata.</summary>
public sealed class TaskConfiguration : IEntityTypeConfiguration<Backend.Domain.Tasks.Task>
{
    public void Configure(EntityTypeBuilder<Backend.Domain.Tasks.Task> builder)
    {
        builder.ToTable("Task", "dbo");
        builder.HasKey(task => task.Id);
        builder.Property(task => task.Id)
            .HasConversion(id => id.Value, value => TaskId.Create(value))
            .ValueGeneratedOnAdd();
        builder.Property(task => task.Title).HasMaxLength(500).IsRequired();
        builder.Property(task => task.IsCompleted).IsRequired();
        builder.Property(task => task.IsActive).IsRequired();
        builder.Property<int>("StableOrder").IsRequired().HasDefaultValue(0);
        builder.Property<byte[]>("RowVersion").IsRowVersion();
        builder.HasIndex("StableOrder", nameof(Backend.Domain.Tasks.Task.Id));
    }
}
