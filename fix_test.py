import re

with open(r'C:\Projects\IndiaWorks\tests\IndiaWorks.Application.Tests\E05\CreateJobDraftTests.cs', 'r') as f:
    content = f.read()

# Remove debug Console.WriteLine statements
content = content.replace(
    '        // Debug\n        Console.WriteLine(f"DEBUG: IsSuccess={result.IsSuccess}, ErrorCode={result.ErrorCode}, ErrorMessage={result.ErrorMessage}");\n        Console.WriteLine(f"DEBUG: OrgId={request.OrganisationId}, CallerId={request.CallerUserAccountId}");\n        var debugMembership = await _membershipRepo.GetAsync(request.OrganisationId, request.CallerUserAccountId);\n        Console.WriteLine(f"DEBUG: Found membership={debugMembership != null}, Status={debugMembership?.Status}, Role={debugMembership?.Role}");\n',
    '')

# Remove debug membership output in happy path
content = content.replace(
    '        Console.WriteLine(f"DEBUG: membership OrgId={membership.OrganisationId}, UserId={membership.UserAccountId}, Status={membership.Status}");\n\n',
    '')

content = content.replace(
    '        // Check repo contents\n                var allMemberships = _membershipRepo.Memberships;\n                Console.WriteLine(f"DEBUG: Repo has {allMemberships.Count} memberships");\n                foreach (var m in allMemberships)\n                {\n                    Console.WriteLine(f"DEBUG: Repo membership OrgId={m.OrganisationId}, UserId={m.UserAccountId}, Status={m.Status}");\n                }\n\n',
    '')

# Fix orgId: replace "var orgId = Guid.NewGuid();" with "var orgId = organisation.Id;"
# This fixes the bug where the request uses a random Guid instead of the organisation's Id
content = re.sub(
    r'(var creatorId = Guid\.NewGuid\(\);\n)(\s+)var orgId = Guid\.NewGuid\(\);\n',
    r'\1\2var orgId = organisation.Id;\n',
    content
)

# Fix assertions that reference orgId for happy path test
content = content.replace('Assert.Equal(orgId, result.OrganisationId)', 'Assert.Equal(organisation.Id, result.OrganisationId)')
content = content.replace('Assert.Equal(orgId, jobPosting.OrganisationId)', 'Assert.Equal(organisation.Id, jobPosting.OrganisationId)')

with open(r'C:\Projects\IndiaWorks\tests\IndiaWorks.Application.Tests\E05\CreateJobDraftTests.cs', 'w') as f:
    f.write(content)

print("File updated successfully")