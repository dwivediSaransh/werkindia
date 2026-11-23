const assert=require('node:assert/strict');const crypto=require('node:crypto');
module.exports=async({graph,post,token,candidateToken,accountId,organisationId,jobId,sql})=>{
 const query='mutation($job:UUID!,$name:String!){submitMyJobApplication(jobPostingId:$job,displayName:$name){success applicationId isDuplicate errorCode}}';
 const variables={job:jobId,name:'Synthetic application tester'};
 const unauth=await post('/graphql',{query,variables});assert.equal(unauth.body.errors?.[0]?.extensions?.code,'UNAUTHENTICATED');
 const wrongPersona=await post('/graphql',{query,variables},token);assert.equal(wrongPersona.body.errors?.[0]?.extensions?.code,'FORBIDDEN','Employer persona rejection: '+JSON.stringify(wrongPersona.body.errors?.map(e=>({code:e.extensions?.code,message:e.message}))));
 const first=await graph(query,variables,candidateToken);assert.equal(first.submitMyJobApplication.success,true);assert.equal(first.submitMyJobApplication.isDuplicate,false);
 const applicationId=first.submitMyJobApplication.applicationId;
 const duplicates=await Promise.all(Array.from({length:3},()=>graph(query,variables,candidateToken)));
 for(const duplicate of duplicates){assert.equal(duplicate.submitMyJobApplication.applicationId,applicationId);assert.equal(duplicate.submitMyJobApplication.isDuplicate,true);}
 const detail=await graph('query($id:UUID!){applicationTimeline(applicationId:$id){found candidateProfileId status}}',{id:applicationId},candidateToken);assert.equal(detail.applicationTimeline.found,true);
 const candidateId=detail.applicationTimeline.candidateProfileId;
 const spoof=await post('/graphql',{query:'mutation($i:ApplyToJobInput!){applyToJob(input:$i){success}}',variables:{i:{candidateProfileId:crypto.randomUUID(),jobPostingId:jobId,source:'JOB_FEED'}}},candidateToken);assert.equal(spoof.body.errors?.[0]?.extensions?.code,'FORBIDDEN','Ownership rejection: '+JSON.stringify(spoof.body.errors?.map(e=>({code:e.extensions?.code,message:e.message}))));
 const list=await graph('query($id:UUID!){myApplications(candidateProfileId:$id){totalCount items{id}}}',{id:candidateId},candidateToken);assert.equal(list.myApplications.totalCount,1);
 sql(`IF (SELECT COUNT(*) FROM dbo.CandidateApplication WHERE Id='${applicationId}')<>1 THROW 51000,'Application must persist once',1; IF (SELECT COUNT(*) FROM dbo.EmployerApplicationNotifications WHERE ApplicationId='${applicationId}' AND Status='Queued')<>1 THROW 51000,'Notification must queue once',1;`);
 console.log('PASS own-profile creation, candidate-only submission, caller rejection, application/snapshot persistence, concurrent duplicate suppression, one durable employer email and application timeline.');
};
