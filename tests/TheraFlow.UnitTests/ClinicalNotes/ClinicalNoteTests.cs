using TheraFlow.ClinicalNotes.Domain;
using TheraFlow.Shared.Exceptions;

namespace TheraFlow.UnitTests.ClinicalNotes;

public class ClinicalNoteTests
{
    [Fact]
    public void CreateDraft_CreatesNoteInDraftStatus()
    {
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Session went well.");

        Assert.Equal(ClinicalNoteStatus.Draft, note.Status);
        Assert.Null(note.SignedAtUtc);
        Assert.Null(note.SignedByTherapistId);
        Assert.Empty(note.Amendments);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateDraft_ThrowsValidation_WhenContentEmpty(string? content)
    {
        Assert.Throws<ValidationFailedException>(() =>
            ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), content!));
    }

    [Fact]
    public void UpdateContent_WhenDraft_Succeeds()
    {
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Initial content.");

        note.UpdateContent("Revised content.");

        Assert.Equal("Revised content.", note.Content);
    }

    [Fact]
    public void UpdateContent_WhenSigned_ThrowsConflict()
    {
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Initial content.");
        note.Sign(Guid.NewGuid());

        var ex = Assert.Throws<ConflictException>(() => note.UpdateContent("Trying to sneak an edit in."));

        Assert.Equal("Initial content.", note.Content); // content is untouched after the failed attempt
        Assert.Contains("immutable", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Sign_FromDraft_SetsSignedStatusAndTimestampAndSigner()
    {
        var signingTherapistId = Guid.NewGuid();
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Final content.");
        var beforeSigning = DateTimeOffset.UtcNow;

        note.Sign(signingTherapistId);

        Assert.Equal(ClinicalNoteStatus.Signed, note.Status);
        Assert.Equal(signingTherapistId, note.SignedByTherapistId);
        Assert.NotNull(note.SignedAtUtc);
        Assert.True(note.SignedAtUtc >= beforeSigning);
    }

    [Fact]
    public void Sign_WhenAlreadySigned_ThrowsConflict()
    {
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Content.");
        note.Sign(Guid.NewGuid());

        Assert.Throws<ConflictException>(() => note.Sign(Guid.NewGuid()));
    }

    [Fact]
    public void AddAmendment_WhenSigned_Succeeds_AndNeverAltersOriginalContent()
    {
        var authorId = Guid.NewGuid();
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Original text.");
        note.Sign(authorId);

        var amendment = note.AddAmendment("Clarifying addendum.", authorId, "Patient requested clarification.");

        Assert.Equal("Original text.", note.Content); // append-only: original is never rewritten
        Assert.Single(note.Amendments);
        Assert.Same(amendment, note.Amendments[0]);
        Assert.Equal("Clarifying addendum.", amendment.Content);
        Assert.Equal("Patient requested clarification.", amendment.Reason);
        Assert.Equal(authorId, amendment.CreatedByTherapistId);
        Assert.Equal(note.Id, amendment.ClinicalNoteId);
    }

    [Fact]
    public void AddAmendment_WhenDraft_ThrowsConflict()
    {
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Content.");

        Assert.Throws<ConflictException>(() => note.AddAmendment("Addendum.", Guid.NewGuid(), "Some reason."));
    }

    [Theory]
    [InlineData("", "valid reason")]
    [InlineData("valid content", "")]
    [InlineData(null, "valid reason")]
    [InlineData("valid content", null)]
    public void AddAmendment_ThrowsValidation_WhenContentOrReasonEmpty(string? content, string? reason)
    {
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Content.");
        note.Sign(Guid.NewGuid());

        Assert.Throws<ValidationFailedException>(() => note.AddAmendment(content!, Guid.NewGuid(), reason!));
    }

    [Fact]
    public void AddAmendment_MultipleAmendments_AreAllAppendedInOrder()
    {
        var note = ClinicalNote.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Content.");
        note.Sign(Guid.NewGuid());

        note.AddAmendment("First correction.", Guid.NewGuid(), "reason 1");
        note.AddAmendment("Second correction.", Guid.NewGuid(), "reason 2");

        Assert.Equal(2, note.Amendments.Count);
        Assert.Equal("First correction.", note.Amendments[0].Content);
        Assert.Equal("Second correction.", note.Amendments[1].Content);
    }
}
