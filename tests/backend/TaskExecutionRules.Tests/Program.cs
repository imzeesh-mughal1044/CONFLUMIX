#nullable enable
using Conflumix.Api;

if(args.Contains("--publisher-skills")){await ForgePublisherSkillsChecks.Run();return;}

if(args.Contains("--categories")){await ForgeCategoryChecks.Run();return;}

if(args.Contains("--notifications")){await ForgeNotificationIntegrationChecks.Run();return;}
if(args.Contains("--notification-classification")){await ForgeNotificationRecoveryChecks.Classification();return;}
if(args.Contains("--notification-prices")){await ForgeNotificationRecoveryChecks.Prices();return;}
if(args.Contains("--price-notification-contract")){ForgeNotificationRecoveryChecks.PriceContract();return;}

if(args.Contains("--pending-ds")){await PendingDsDatabaseChecks.Run();return;}

if(args.Contains("--inspect")){await ExecutionDatabaseInspection.Run();return;}
if(args.Contains("--enhancement")){await EnhancementDatabaseChecks.Run();return;}
if(args.Contains("--profile-reads")){await ProfileReadDatabaseChecks.Run();return;}
if(args.Contains("--constraints")){await ExecutionDatabaseInspection.RunConstraints();return;}
if(args.Contains("--analytics")){await AnalyticsDatabaseChecks.Run();return;}
if(args.Contains("--feedback")){await FeedbackDatabaseChecks.Run();return;}
if(args.Contains("--private-storage")){await LiveStorageDatabaseChecks.Run();return;}
await PrivateStorageChecks.Run();

if(!TaskExecutionRules.ValidFeedback(1,new string('x',2000)) || !TaskExecutionRules.ValidFeedback(5,"Useful delivery"))
    throw new Exception("Shared review rating/comment boundary rejected");
foreach(var invalid in new (int? Rating,string? Comment)[]{(null,"Feedback"),(0,"Feedback"),(6,"Feedback"),(3,new string('x',2001))})
    if(TaskExecutionRules.ValidFeedback(invalid.Rating,invalid.Comment))throw new Exception("Invalid shared review boundary accepted");
if(!TaskExecutionRules.ValidFeedback(3,null,true)||!TaskExecutionRules.ValidFeedback(null,"Useful work",false)||TaskExecutionRules.ValidFeedback(null," ",false)||TaskExecutionRules.ValidFeedback(null,"Useful work",true))throw new Exception("Approved FORGE optional feedback rules failed");
Console.WriteLine("FORGE publisher/solver optional-feedback boundaries passed.");
Console.WriteLine("Shared hosted review constraint boundaries passed (1–5 rating, 1–2000 trimmed characters).");

var owner=Guid.NewGuid();var solver=Guid.NewGuid();var other=Guid.NewGuid();
if(!TaskExecutionRules.IsParticipant(owner,owner,solver)||!TaskExecutionRules.IsParticipant(solver,owner,solver)||TaskExecutionRules.IsParticipant(other,owner,solver))throw new Exception("Participant isolation failed");
var states=new[]{"draft","published","receiving_proposals","under_review","solver_selected","in_progress","submitted","revision","completed","closed","cancelled","expired","disputed"};
foreach(var state in states)
foreach(var assignment in new[]{"active","completed","cancelled","disputed"})
foreach(var allowedRole in new[]{false,true})
{
    var working=state is "solver_selected" or "in_progress" or "revision";
    if(TaskExecutionRules.CanSubmit(state,assignment,allowedRole)!=(working&&assignment=="active"&&allowedRole))throw new Exception("Submission state/role failed");
    if(TaskExecutionRules.CanReview(state,assignment,allowedRole)!=(state=="submitted"&&assignment=="active"&&allowedRole))throw new Exception("Review state/role failed");
    if(TaskExecutionRules.CanCancel(state,assignment,allowedRole)!=(working&&assignment=="active"&&allowedRole))throw new Exception("Cancellation state/role failed");
    if(TaskExecutionRules.CanStart(state,assignment,allowedRole)!=(state=="solver_selected"&&assignment=="active"&&allowedRole))throw new Exception("Start state/role failed");
    if(TaskExecutionRules.CanNote(state,assignment)!=((working||state=="submitted")&&assignment=="active"))throw new Exception("Progress note lifecycle failed");
}
foreach(var links in new[]{new[]{"javascript:alert(1)"},new[]{"http://example.com"},new[]{"https://user:password@example.com"},Enumerable.Repeat("https://example.com",6).ToArray()})
    if(TaskExecutionRules.ValidLinks(links))throw new Exception("Unsafe or excessive links accepted");
if(!TaskExecutionRules.ValidLinks([])||!TaskExecutionRules.ValidLinks(["https://example.com/deliverable"]))throw new Exception("Supported link rejected");
Console.WriteLine("Execution participant, lifecycle and safe-link rules passed (13 states × 4 assignment states × 2 role cases).");
