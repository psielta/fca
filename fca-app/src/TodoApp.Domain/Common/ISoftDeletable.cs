namespace TodoApp.Domain.Common;

public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTime? DeletedAt { get; }
    string? DeletedBy { get; }

    void SoftDelete(string? deletedBy = null);
    void Restore();
}
