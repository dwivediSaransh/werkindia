using System;
using System.Linq;
using IndiaWorks.Domain.E10;
using Xunit;

namespace IndiaWorks.Domain.Tests.E10;

public sealed class RelationshipJobsNotesTagsTests
{
    [Fact]
    public void RelationshipJob_Create_ValidInputs_Succeeds()
    {
        var relId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var link = EmployerCandidateRelationshipJob.Create(relId, jobId, appId, now);

        Assert.Equal(relId, link.EmployerCandidateRelationshipId);
        Assert.Equal(jobId, link.JobPostingId);
        Assert.Equal(appId, link.CandidateApplicationId);
        Assert.Equal(now, link.LinkedAt);
    }

    [Fact]
    public void RelationshipJob_Create_EmptyIds_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateRelationshipJob.Create(Guid.Empty, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateRelationshipJob.Create(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void CandidateNote_Create_ValidInputs_TrimsAndSucceeds()
    {
        var relId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var note = EmployerCandidateNote.Create(relId, authorId, "  Great candidate for warehouse operations.  ", now);

        Assert.NotEqual(Guid.Empty, note.Id);
        Assert.Equal(relId, note.EmployerCandidateRelationshipId);
        Assert.Equal(authorId, note.AuthorUserAccountId);
        Assert.Equal("Great candidate for warehouse operations.", note.Note);
        Assert.Equal(now, note.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CandidateNote_Create_EmptyOrWhitespace_ThrowsArgumentException(string text)
    {
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateNote.Create(Guid.NewGuid(), Guid.NewGuid(), text));
    }

    [Fact]
    public void CandidateNote_Create_ExceedsMaxLength_ThrowsArgumentException()
    {
        var longText = new string('a', EmployerCandidateNote.MaxNoteLength + 1);
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateNote.Create(Guid.NewGuid(), Guid.NewGuid(), longText));
    }

    [Fact]
    public void CandidateTag_Create_ValidInputs_TrimsAndSucceeds()
    {
        var orgId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var tag = EmployerCandidateTag.Create(orgId, "  Forklift Certified  ", now);

        Assert.NotEqual(Guid.Empty, tag.Id);
        Assert.Equal(orgId, tag.OrganisationId);
        Assert.Equal("Forklift Certified", tag.Name);
        Assert.Equal(now, tag.CreatedAt);
        Assert.Empty(tag.Assignments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CandidateTag_Create_EmptyOrWhitespace_ThrowsArgumentException(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateTag.Create(Guid.NewGuid(), name));
    }

    [Fact]
    public void CandidateTag_Create_ExceedsMaxLength_ThrowsArgumentException()
    {
        var longName = new string('x', EmployerCandidateTag.MaxNameLength + 1);
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateTag.Create(Guid.NewGuid(), longName));
    }

    [Fact]
    public void CandidateTagAssignment_Create_ValidInputs_Succeeds()
    {
        var relId = Guid.NewGuid();
        var tagId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var assignment = EmployerCandidateTagAssignment.Create(relId, tagId, userId, now);

        Assert.Equal(relId, assignment.EmployerCandidateRelationshipId);
        Assert.Equal(tagId, assignment.EmployerCandidateTagId);
        Assert.Equal(userId, assignment.AssignedByUserAccountId);
        Assert.Equal(now, assignment.AssignedAt);
    }

    [Fact]
    public void Relationship_AggregateMethods_LinkJob_AddNote_AssignTag_UpdatesInteractions()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var rel = EmployerCandidateRelationship.Create(orgId, candidateId);

        var jobId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var tagId = Guid.NewGuid();

        var jobLink = rel.LinkJob(jobId);
        Assert.Single(rel.LinkedJobs);
        Assert.Equal(jobId, jobLink.JobPostingId);

        // Idempotent link
        var sameJobLink = rel.LinkJob(jobId);
        Assert.Single(rel.LinkedJobs);
        Assert.Same(jobLink, sameJobLink);

        var note = rel.AddNote(authorId, "Candidate contacted via phone.");
        Assert.Single(rel.Notes);
        Assert.Equal("Candidate contacted via phone.", note.Note);

        var assignment = rel.AssignTag(tagId, authorId);
        Assert.Single(rel.TagAssignments);
        Assert.Equal(tagId, assignment.EmployerCandidateTagId);

        // Idempotent tag assign
        var sameAssignment = rel.AssignTag(tagId, authorId);
        Assert.Single(rel.TagAssignments);
        Assert.Same(assignment, sameAssignment);

        var removed = rel.RemoveTag(tagId);
        Assert.True(removed);
        Assert.Empty(rel.TagAssignments);

        var removedAgain = rel.RemoveTag(tagId);
        Assert.False(removedAgain);
    }
}
