const assert=require('node:assert/strict');
module.exports=async function verifyPublication({graph,post,token,accountId,organisationId,jobId,candidateToken,sql}) {
 const references=await graph('{geographies(type:CITY){id name}}',{},token);
 assert.ok(references.geographies.length>0,'Canonical city seed must exist');
 const input={jobPostingId:jobId,organisationId,callerUserAccountId:accountId};
 const terms={...input,geographyId:references.geographies[0].id,monthlySalaryMin:22000,monthlySalaryMax:28000};
 const save='mutation($i:JobTermsRequestInput!){saveJobTerms(input:$i){isSuccess errorCode}}';
 const publish='mutation($i:JobLifecycleInput!){publishJob(input:$i){isSuccess status errorCode}}';
 const unauth=await post('/graphql',{query:publish,variables:{i:input}});
 assert.equal(unauth.body.errors?.[0]?.extensions?.code,'UNAUTHENTICATED');
 const invalid=await graph(save,{i:{...terms,monthlySalaryMax:1}},token);assert.equal(invalid.saveJobTerms.errorCode,'VALIDATION_FAILED');
 const saved=await graph(save,{i:terms},token);assert.equal(saved.saveJobTerms.isSuccess,true);
 const noPlan=await graph(publish,{i:input},token);assert.equal(noPlan.publishJob.errorCode,'ENTITLEMENT_DENIED');
 const activate=await graph('mutation($id:UUID!){activateFreeEvaluation(organisationId:$id){isSuccess errorCode}}',{id:organisationId},token);assert.equal(activate.activateFreeEvaluation.isSuccess,true);
 const repeat=await graph('mutation($id:UUID!){activateFreeEvaluation(organisationId:$id){isSuccess errorCode}}',{id:organisationId},token);assert.equal(repeat.activateFreeEvaluation.isSuccess,false);
 const draftDetail=await graph('query($id:UUID!){jobDetail(id:$id){id}}',{id:jobId},token);assert.equal(draftDetail.jobDetail,null);
 const published=await graph(publish,{i:input},token);assert.equal(published.publishJob.isSuccess,true);
 if(process.env.INDIAWORKS_VERIFY_APPLICATION_EMAIL==='true') await require('./verify-application-email.cjs')({graph,post,token,candidateToken,accountId,organisationId,jobId,sql});
 const search=async()=> (await graph('{jobSearch(input:{first:100}){items{jobPostingId title minSalary maxSalary primaryCity roleName}}}',{},token)).jobSearch.items;
 let items=await search();let found=items.find(j=>j.jobPostingId===jobId);assert.ok(found,'Published job must appear immediately');assert.equal(found.minSalary,22000);assert.ok(found.primaryCity);assert.ok(found.roleName);
 const immutable=await graph(save,{i:terms},token);assert.equal(immutable.saveJobTerms.errorCode,'INVALID_STATE_TRANSITION');
 const paused=await graph('mutation($i:JobLifecycleInput!){pauseJob(input:$i){isSuccess errorCode}}',{i:input},token);assert.equal(paused.pauseJob.isSuccess,true);assert.equal((await search()).some(j=>j.jobPostingId===jobId),false);
 const resumed=await graph('mutation($i:JobLifecycleInput!){resumeJob(input:$i){isSuccess errorCode}}',{i:input},token);assert.equal(resumed.resumeJob.isSuccess,true);assert.equal((await search()).filter(j=>j.jobPostingId===jobId).length,1);
 const spoofed=await post('/graphql',{query:publish,variables:{i:{...input,callerUserAccountId:require('node:crypto').randomUUID()}}},token);
 assert.equal(spoofed.body.errors?.[0]?.extensions?.code,'FORBIDDEN');
 const roles=await graph('{roles(isActive:true){id}}',{},token);
 for(let index=0;index<3;index++) {
  const created=await graph('mutation($i:CreateJobDraftInput!){createJobDraft(input:$i){isSuccess jobPostingId}}',{i:{organisationId,callerUserAccountId:accountId,title:'Quota test '+index,description:'Synthetic quota validation.',engagementMode:'FullTime',roleId:roles.roles[0].id,vacancyCount:1}},token);
  const slotInput={...input,jobPostingId:created.createJobDraft.jobPostingId};
  const configured=await graph(save,{i:{...terms,...slotInput}},token);assert.equal(configured.saveJobTerms.isSuccess,true);
  const attempt=await graph(publish,{i:slotInput},token);
  assert.equal(attempt.publishJob.errorCode,'PAYMENT_REQUIRED','The second distinct free job must require payment');
 }
 const closed=await graph('mutation($i:JobLifecycleInput!){closeJob(input:$i){isSuccess errorCode}}',{i:input},token);assert.equal(closed.closeJob.isSuccess,true);assert.equal((await search()).some(j=>j.jobPostingId===jobId),false);
 console.log('PASS authenticated terms, free-plan activation, duplicate activation rejection, salary validation, publish/search atomicity, canonical city/pay/role, draft privacy and pause/resume/close visibility.');
};
