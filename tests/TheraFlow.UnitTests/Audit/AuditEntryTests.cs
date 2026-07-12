using TheraFlow.Audit.Domain;
using TheraFlow.Shared.Audit;

namespace TheraFlow.UnitTests.Audit;

public class AuditEntryTests
{
    [Fact]
    public void Create_PopulatesAllFieldsAndStampsTimestamp()
    {
        var userId = Guid.NewGuid();
        var entityId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var beforeCreate = DateTimeOffset.UtcNow;

        var entry = AuditEntry.Create(userId, "Therapist", AuditAction.Sign, "ClinicalNote", entityId, patientId, "{\"note\":true}");

        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(userId, entry.UserId);
        Assert.Equal("Therapist", entry.UserRole);
        Assert.Equal(AuditAction.Sign, entry.Action);
        Assert.Equal("ClinicalNote", entry.EntityType);
        Assert.Equal(entityId, entry.EntityId);
        Assert.Equal(patientId, entry.PatientId);
        Assert.Equal("{\"note\":true}", entry.Metadata);
        Assert.True(entry.TimestampUtc >= beforeCreate);
    }

    [Fact]
    public void Create_AllowsNullPatientIdAndMetadata()
    {
        var entry = AuditEntry.Create(Guid.NewGuid(), "Admin", AuditAction.Read, "SomeEntity", Guid.NewGuid(), patientId: null);

        Assert.Null(entry.PatientId);
        Assert.Null(entry.Metadata);
    }

    [Fact]
    public void Create_EachCallProducesADistinctId()
    {
        var first = AuditEntry.Create(Guid.NewGuid(), "Admin", AuditAction.Read, "X", Guid.NewGuid(), null);
        var second = AuditEntry.Create(Guid.NewGuid(), "Admin", AuditAction.Read, "X", Guid.NewGuid(), null);

        Assert.NotEqual(first.Id, second.Id);
    }
}
