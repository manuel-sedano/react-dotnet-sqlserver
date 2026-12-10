using Backend.Domain.Common;

namespace Backend.Domain.ValueObjects
{
    public sealed class UserId : ValueObject
    {
        public Guid Value { get; }

        private UserId(Guid value)
        {
            Value = value;
        }

        public static UserId Create(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("UserId cannot be empty.", nameof(value));

            return new UserId(value);
        }

        public static UserId CreateNew() => new(Guid.NewGuid());

        public static UserId From(Guid value) => Create(value);

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Value;
        }

        public override string ToString() => Value.ToString();
    }
}

namespace Backend.Domain.Tasks
{
    /// <summary>
    /// A persistence-independent task and its lifecycle state.
    /// </summary>
    public sealed class TaskItem : ISoftDelete
    {
        private TaskItem(Guid id, string title)
        {
            Id = id;
            Title = title;
            IsActive = true;
        }

        /// <summary>Gets the stable task identity.</summary>
        public Guid Id { get; private set; }

        /// <summary>Stable list-order metadata.</summary>
        public long SortOrder { get; private set; }

        /// <summary>Gets the task title.</summary>
        public string Title { get; private set; }

        /// <summary>Gets whether the task has been completed.</summary>
        public bool IsCompleted { get; private set; }

        /// <inheritdoc />
        public bool IsActive { get; private set; }

        /// <summary>Optimistic-concurrency token populated by persistence.</summary>
        public byte[] RowVersion { get; private set; } = [];

        /// <summary>Creates an active, incomplete task.</summary>
        public static TaskItem Create(string title) => new(Guid.NewGuid(), NormalizeTitle(title));

        /// <summary>Changes the task title without changing its lifecycle state.</summary>
        public void EditTitle(string title) => Title = NormalizeTitle(title);

        /// <summary>Changes the task title without changing its lifecycle state.</summary>
        public void UpdateTitle(string title) => EditTitle(title);

        /// <summary>Toggles the task completion state.</summary>
        public void ToggleCompletion() => IsCompleted = !IsCompleted;

        /// <summary>Marks the task complete.</summary>
        public void MarkComplete() => IsCompleted = true;

        /// <summary>Marks the task incomplete.</summary>
        public void MarkIncomplete() => IsCompleted = false;

        /// <summary>Soft-deletes the task.</summary>
        public void Delete() => IsActive = false;

        private static string NormalizeTitle(string title)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            return title.Trim();
        }
    }
}
