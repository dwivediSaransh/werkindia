using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E09;
namespace IndiaWorks.Domain.Tests.E09;
public sealed class EmployerApplicationNotificationTests
{
 [Fact] public void CreatorGetsTheAlertAndHistoricalJobsFallBackToTheOwner()
 {
  var org=Guid.NewGuid();var owner=OrganisationMembership.Create(org,Guid.NewGuid(),OrganisationRole.Owner);var creator=OrganisationMembership.Create(org,Guid.NewGuid(),OrganisationRole.Recruiter);
  var notice=EmployerApplicationNotification.Create(Guid.NewGuid(),Guid.NewGuid(),org,creator.UserAccountId,[owner,creator]);Assert.Equal(creator.UserAccountId,notice.RecipientAccountId);
  var legacy=EmployerApplicationNotification.Create(Guid.NewGuid(),Guid.NewGuid(),org,null,[creator,owner]);Assert.Equal(owner.UserAccountId,legacy.RecipientAccountId);
 }
 [Fact] public void DeliveryRetriesAreBoundedAndAcceptanceIsNotDelivery()
 {
  var org=Guid.NewGuid();var owner=OrganisationMembership.Create(org,Guid.NewGuid(),OrganisationRole.Owner);
  var notice=EmployerApplicationNotification.Create(Guid.NewGuid(),Guid.NewGuid(),org,null,[owner]);
  for(int i=0;i<5;i++){notice.Claim(DateTime.UtcNow);notice.Fail("EMAIL_HTTP_503",true,DateTime.UtcNow);}
  Assert.Equal("Failed",notice.Status);Assert.Equal(5,notice.Attempts);
  var accepted=EmployerApplicationNotification.Create(Guid.NewGuid(),Guid.NewGuid(),org,null,[owner]);accepted.Claim(DateTime.UtcNow);accepted.Accept("synthetic-id",DateTime.UtcNow);Assert.Equal("Accepted",accepted.Status);Assert.NotNull(accepted.AcceptedAt);
 }
 [Fact] public void MissingEmployerIsBlockedInsteadOfSendingToAnArbitraryContact()
 {var notice=EmployerApplicationNotification.Create(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),null,[]);Assert.Equal("Blocked",notice.Status);Assert.Null(notice.RecipientAccountId);}
}
