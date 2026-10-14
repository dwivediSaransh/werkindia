using System;
using System.Linq;
using IndiaWorks.Domain.E08;
using Xunit;

namespace IndiaWorks.Domain.Tests.E08;

public class ApplicationSnapshotAndEventTests
{
    [Fact]
    public void ApplicationSnapshot_Create_ValidParameters_SetsProperties()
    {
        var appId = Guid.NewGuid();
        var candidateJson = "{\"fullName\":\"Rajesh Kumar\",\"experienceYears\":4}";
        var jobJson = "{\"title\":\"CNC Machinist\",\"openings\":2}";
        var now = DateTime.UtcNow;

        var snapshot = ApplicationSnapshot.Create(appId, candidateJson, jobJson, now);

        Assert.Equal(appId, snapshot.CandidateApplicationId);
        Assert.Equal(candidateJson, snapshot.CandidateSnapshotJson);
        Assert.Equal(jobJson, snapshot.JobSnapshotJson);
        Assert.Equal(now, snapshot.CreatedAt);
    }

    [Fact]
    public void ApplicationSnapshot_Create_InvalidParameters_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ApplicationSnapshot.Create(Guid.Empty, "{}", "{}"));

        Assert.Throws<ArgumentException>(() =>
            ApplicationSnapshot.Create(Guid.NewGuid(), "", "{}"));

        Assert.Throws<ArgumentException>(() =>
            ApplicationSnapshot.Create(Guid.NewGuid(), "{}", "   "));
    }

    [Fact]
    public void CandidateApplication_SetSnapshot_AttachesSnapshot()
    {
        var app = CandidateApplication.Create(Guid.NewGuid(), Guid.NewGuid());
        app.SetSnapshot("{\"profile\":\"data\"}", "{\"job\":\"data\"}");

        Assert.NotNull(app.Snapshot);
        Assert.Equal(app.Id, app.Snapshot.CandidateApplicationId);
        Assert.Equal("{\"profile\":\"data\"}", app.Snapshot.CandidateSnapshotJson);
    }

    [Fact]
    public void ApplicationRequirementAnswer_Create_ValidParameters_SetsProperties()
    {
        var appId = Guid.NewGuid();
        var answer = ApplicationRequirementAnswer.Create(
            appId,
            ApplicationRequirementType.Screening,
            "has_commercial_driving_license",
            "{\"answer\":true}",
            AnswerEvaluationStatus.Pass);

        Assert.NotEqual(Guid.Empty, answer.Id);
        Assert.Equal(appId, answer.CandidateApplicationId);
        Assert.Equal(ApplicationRequirementType.Screening, answer.RequirementType);
        Assert.Equal("has_commercial_driving_license", answer.RequirementKey);
        Assert.Equal("{\"answer\":true}", answer.AnswerJson);
        Assert.Equal(AnswerEvaluationStatus.Pass, answer.EvaluationStatus);
    }

    [Fact]
    public void CandidateApplication_AddRequirementAnswer_CollectsAnswers()
    {
        var app = CandidateApplication.Create(Guid.NewGuid(), Guid.NewGuid());
        app.AddRequirementAnswer(ApplicationRequirementType.Skill, "Welding_MIG", "{\"years\":3}", AnswerEvaluationStatus.Pass);
        app.AddRequirementAnswer(ApplicationRequirementType.Language, "Hindi", "{\"fluency\":\"Fluent\"}", AnswerEvaluationStatus.Pass);

        Assert.Equal(2, app.RequirementAnswers.Count);
        Assert.Contains(app.RequirementAnswers, a => a.RequirementKey == "Welding_MIG");
        Assert.Contains(app.RequirementAnswers, a => a.RequirementKey == "Hindi");
    }

    [Fact]
    public void CandidateApplication_Create_RecordsAppliedEventAutomatically()
    {
        var app = CandidateApplication.Create(Guid.NewGuid(), Guid.NewGuid());

        Assert.Single(app.Events);
        var evt = app.Events.First();
        Assert.Equal(ApplicationEventType.Applied, evt.EventType);
        Assert.Equal(ApplicationActorType.Candidate, evt.ActorType);
        Assert.Equal(app.Id, evt.CandidateApplicationId);
    }

    [Fact]
    public void CandidateApplication_UpdateStatus_RecordsCorrespondingLifecycleEvent()
    {
        var app = CandidateApplication.Create(Guid.NewGuid(), Guid.NewGuid());
        var employerId = Guid.NewGuid();

        app.UpdateStatus(ApplicationStatus.Shortlisted, ApplicationActorType.Employer, employerId);

        Assert.Equal(2, app.Events.Count);
        var secondEvt = app.Events.Last();
        Assert.Equal(ApplicationEventType.Shortlisted, secondEvt.EventType);
        Assert.Equal(ApplicationActorType.Employer, secondEvt.ActorType);
        Assert.Equal(employerId, secondEvt.ActorUserAccountId);
    }

    [Fact]
    public void CandidateContactEvent_Create_ValidParameters_SetsProperties()
    {
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var contactEvt = CandidateContactEvent.Create(
            candidateId,
            jobId,
            ContactChannel.Call,
            appId,
            "Initiated",
            now);

        Assert.NotEqual(Guid.Empty, contactEvt.Id);
        Assert.Equal(candidateId, contactEvt.CandidateProfileId);
        Assert.Equal(jobId, contactEvt.JobPostingId);
        Assert.Equal(appId, contactEvt.CandidateApplicationId);
        Assert.Equal(ContactChannel.Call, contactEvt.Channel);
        Assert.Equal("Initiated", contactEvt.Outcome);
        Assert.Equal(now, contactEvt.OccurredAt);
    }
}
