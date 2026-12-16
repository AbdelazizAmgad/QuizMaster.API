using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Data;
using QuizMaster.API.Extensions;
using QuizMaster.API.Models;
using QuizMaster.API.Utilities.DbSeeding;

var dbName = "QuizMaster_Check_" + Guid.NewGuid().ToString("N");
var connection = $@"Server=(localdb)\MSSQLLocalDB;Database={dbName};Integrated Security=True;TrustServerCertificate=True;Connect Timeout=30";
var password = "Qm1!" + Guid.NewGuid().ToString("N");
const string adminEmail = "admin@example.test";
var passed = 0;
var failed = 0;
var created = false;
var phase = "Configure API";
void Check(bool ok, string message)
{
    if (ok) passed++; else failed++;
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + message);
}
try
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions {
        ApplicationName = typeof(ApplicationDbContext).Assembly.GetName().Name,
        EnvironmentName = "Development"
    });
    builder.Configuration.Sources.Clear();
    builder.Configuration.AddInMemoryCollection(new Dictionary<string,string?> {
        ["ConnectionStrings:DefaultConnection"] = connection,
        ["Jwt:Key"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(48)),
        ["Jwt:Issuer"] = "QuizMasterChecks", ["Jwt:Audience"] = "LocalOnly",
        ["Jwt:DurationInMinutes"] = "15", ["AdminAccount:Email"] = adminEmail,
        ["AdminAccount:Password"] = password
    });
    builder.Logging.ClearProviders();
    builder.Logging.AddSimpleConsole();
    builder.Logging.AddFilter((category,level) =>
        category?.EndsWith("AttemptExpirationService")==true && level>=LogLevel.Warning);
    builder.WebHost.ConfigureKestrel(o => o.Listen(System.Net.IPAddress.Loopback, 0));
    builder.Services.AddApplicationServices(builder.Configuration);
    await using var app = builder.Build();
    app.UseExceptionHandler();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    phase = "SQL Server LocalDB (MSSQLLocalDB) and EF migrations";
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (db.Database.GetDbConnection().Database != dbName || await db.Database.CanConnectAsync())
        throw new Exception("Expected a new, isolated test database.");
    created = true;
    await db.Database.MigrateAsync();
    Check((await db.Database.GetAppliedMigrationsAsync()).Count() >= 2, "Migrations applied to temporary database");
    phase = "Seed roles and start local API";
    await IdentitySeeder.SeedRolesAsync(app.Services);
    await app.StartAsync();
    using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
    { BaseAddress = new Uri(app.Urls.Single() + "/api/") };

    async Task<JsonNode> Call(string method, string path, string? token, object? data = null,
        int expected = 200, bool required = true)
    {
        phase = method + " " + path;
        using var req = new HttpRequestMessage(new HttpMethod(method), path);
        if (token != null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer",token);
        if (data != null) req.Content = JsonContent.Create(data);
        using var response = await http.SendAsync(req);
        var code = (int)response.StatusCode;
        var text = await response.Content.ReadAsStringAsync();
        if (code != expected && text.TrimStart().StartsWith("{"))
        {
            try
            {
                var problem=JsonNode.Parse(text);
                var detail=problem?["detail"] ?? problem?["errors"];
                if(detail != null && code>=400)
                    Console.WriteLine("INFO  "+detail.ToString().Replace(password,"[hidden]"));
            }
            catch(System.Text.Json.JsonException) { }
        }
        Check(code == expected, $"{phase} -> {code} (expected {expected})");
        if (required && code != expected) throw new Exception("Required setup or API step failed.");
        if (code >= 400 || string.IsNullOrWhiteSpace(text)) return new JsonObject();
        return JsonNode.Parse(text) ?? new JsonObject();
    }

    async Task<string> Login(string email) =>
        (await Call("POST","Auth/login",null,new {email,password}))["token"]!.ToString();
    var admin = await Login(adminEmail);
    var teacherEmail = "teacher@example.test";
    var studentEmail = "student@example.test";
    foreach (var email in new[]{teacherEmail,studentEmail,"other@example.test"})
        await Call("POST","Auth/register",null,new {email,password,confirmedPassword=password,firstName="API",lastName="Tester"});
    var student = await Login(studentEmail);
    await Call("PUT","Auth/profile",student,new {firstName="Local",lastName="Tester"});
    await Call("GET","Auth/profile",student);
    var users = (await Call("GET","Auth/users",admin)).AsArray();
    string Id(string email) => users.Single(x=>x!["email"]!.ToString()==email)!["id"]!.ToString();
    foreach (var email in new[]{teacherEmail,"other@example.test"})
        await Call("PUT","Auth/users/"+Id(email)+"/role",admin,new {newRole="Instructor"});
    var teacher = await Login(teacherEmail);
    var other = await Login("other@example.test");
    await Call("GET","Auth/users",student,null,403,false);
    await Call("GET","Courses",null,null,401,false);
    var course = await Call("POST","Courses",teacher,new {title="Course check"},201);
    Check(course["instructorName"]?.ToString()=="API Tester","Instructor name");
    var coursePath = "Courses/"+course["id"];
    var joinCode = course["joinCode"]!.ToString();
    await Call("GET",coursePath,teacher);
    await Call("PUT",coursePath,teacher,new {title="Course updated"});
    var scratch = await Call("POST","Courses",teacher,new {title="Disposable course"},201);
    await Call("DELETE","Courses/"+scratch["id"],teacher);
    await Call("GET","Courses/"+scratch["id"],teacher,null,404,false);
    var list = await Call("GET","Courses",student);
    Check(!list.ToJsonString().Contains(joinCode),"Course list hides join code from nonmembers");
    var quizzes = coursePath+"/quizzes";
    var startTime=DateTime.UtcNow.AddHours(2);
    var quizBody = new {title="Quiz check",durationInMinutes=30,startTime,endTime=startTime.AddHours(1)};
    await Call("POST",quizzes,student,quizBody,403,false);
    var tempQuiz = await Call("POST",quizzes,teacher,quizBody);
    var tempPath = "Quizzes/"+tempQuiz["id"];
    await Call("PUT",tempPath,teacher,new {title="Updated quiz",durationInMinutes=15,startTime,endTime=startTime.AddHours(1)});
    await Call("DELETE",tempPath,teacher,null,204);
    await Call("GET",tempPath,teacher,null,404,false);
    await Call("POST",quizzes,teacher,new {title="Invalid window",durationInMinutes=60,startTime,endTime=startTime.AddMinutes(5)},400,false);
    var quiz = await Call("POST",quizzes,teacher,quizBody);
    var quizPath = "Quizzes/"+quiz["id"];
    Console.WriteLine("Policy check: student before enrollment");
    await Call("GET",quizPath,student,null,403,false);
    await Call("GET",quizzes,student,null,403,false);
    await Call("POST","Enrollments/join",student,new {joinCode});
    await Call("POST","Enrollments/join",student,new {joinCode},400,false);
    var mine = await Call("GET","Enrollments/my-courses",student);
    Check(mine.AsArray().Any(e=>e!["courseId"]!.ToString()==course["id"]!.ToString()),"Enrollment persisted");
    await Call("GET",quizPath,student);
    var questions = quizPath+"/questions";
    await Call("GET",questions,student,null,403,false);
    Console.WriteLine("Policy check: a different instructor should receive 403");
    await Call("GET",questions,other,null,403,false);
    object Q(int order,int points,bool invalid=false) => new {
        text="C# supports interfaces.",questionType="TrueFalse",points,displayOrder=order,
        options=new[]{new {text="True",isCorrect=true},new {text="False",isCorrect=invalid}}
    };
    await Call("POST",questions,teacher,Q(1,2,true),400,false);
    await Call("POST",questions,teacher,Q(1,0),400,false);
    var second=await Call("POST",questions,teacher,Q(2,2),201);
    var first=await Call("POST",questions,teacher,new {
        text="Which is a value type?",questionType="MultipleChoice",points=5,displayOrder=1,
        options=new[]{new {text="Int32",isCorrect=true},new {text="String",isCorrect=false},new {text="Object",isCorrect=false}}
    },201);
    await Call("POST",questions,teacher,Q(2,2),400,false);
    var items=(await Call("GET",questions,teacher)).AsArray();
    Check(items.Count==2 && items[0]!["id"]!.ToString()==first["id"]!.ToString() &&
        items.Sum(x=>x!["points"]!.GetValue<int>())==7,"Question order and sum of returned points");
    var details=await Call("GET",quizPath,teacher);
    Check(details["questionsCount"]?.ToString()=="2","Quiz question count");
    var item="Questions/"+second["id"];
    await Call("GET",item,other,null,404,false);
    await Call("PUT",item,teacher,Q(2,3));
    var saved=await Call("GET",item,teacher);
    Check(saved["points"]!.ToString()=="3" && saved["options"]!.AsArray().Count==2,"Question and options updated");
    await Call("DELETE",item,teacher,null,204);
    await Call("GET",item,teacher,null,404,false);
    phase="Create test attempt directly via EF";
    db.Attempts.Add(new Attempt { QuizId=Guid.Parse(quiz["id"]!.ToString()),StudentId=Guid.Parse(Id(studentEmail)) });
    await db.SaveChangesAsync();
    await Call("POST",questions,teacher,Q(3,1),400,false);
    await Call("DELETE","Questions/"+first["id"],teacher,null,400,false);
    await Call("PATCH","Auth/users/"+Id(studentEmail)+"/status",admin);
    Console.WriteLine("Policy check: token issued before deactivation");
    await Call("GET","Auth/profile",student,null,401,false);
    Console.WriteLine($"BASELINE   {passed} passed | {failed} failed");
    var originalPass = passed;
    var originalFail = failed;
    try
    {
        // Reactivate the test account after the original 59 checks.
        await Call("PATCH","Auth/users/"+Id(studentEmail)+"/status",admin);
        await Call("GET","Auth/profile",student,null,401,false);
        student = await Login(studentEmail);
        var indexes=db.Model.FindEntityType(typeof(AttemptAnswer))!.GetIndexes();
        Check(indexes.Any(i=>i.IsUnique && i.Properties.Select(k=>k.Name).OrderBy(z=>z)
            .SequenceEqual(new[]{"AttemptId","QuestionId"})), "Unique model index on attempt and question");
        var guest = (await Call("POST","Auth/register",null,new {
            email="second.student@example.test",password,confirmedPassword=password,
            firstName="Second",lastName="Student"
        }))["token"]!.ToString();

        static string S(JsonNode node,string key) => node[key]?.ToString() ??
            throw new InvalidOperationException("Missing response field: "+key);
        static double N(JsonNode node,string key) => node[key]?.GetValue<double>() ?? double.NaN;
        static bool Flag(JsonNode node,string key,bool expected) =>
            node[key]?.GetValue<bool>() == expected;
        static bool Private(JsonNode body) =>
            !body.ToJsonString().Contains("isCorrect",StringComparison.OrdinalIgnoreCase);
        static string OptionId(JsonNode question,bool correct) =>
            S(question["options"]!.AsArray().Single(x=>Flag(x!,"isCorrect",correct))!,"id");
        static object Answer(JsonNode q,bool correct) =>
            new {questionId=S(q,"id"),selectedOptionId=OptionId(q,correct)};

        Console.WriteLine("SECTION  Access, timing and quiz configuration");
        var clock=DateTime.UtcNow;
        var opened=clock.AddHours(-2);
        var closing=clock.AddHours(1);
        async Task<string> NewQuiz(string title, DateTime open, DateTime close,int max=2)
        {
            var body = await Call("POST",quizzes,teacher,new {
                title, startTime=open,endTime=close,durationInMinutes=30,maxAttempts=max
            });
            Check(N(body,"maxAttempts")==max,"Configured attempt limit: "+title);
            return "Quizzes/"+S(body,"id");
        }
        await Call("POST",quizzes,teacher,new {
            title="Zero limit",startTime=opened,endTime=closing,durationInMinutes=30,maxAttempts=0
        },400,false);
        await Call("POST",quizPath+"/start",student,null,400,false);
        var closed=await NewQuiz("Past quiz",clock.AddHours(-3),clock.AddHours(-1));
        await Call("POST",closed+"/questions",teacher,Q(1,1),201);
        await Call("POST",closed+"/start",student,null,400,false);
        var live=await NewQuiz("Weighted quiz",opened,closing);
        var begin=live+"/start";
        var reportPath=live+"/results";
        await Call("POST",begin,student,null,400,false);
        var qa=await Call("POST",live+"/questions",teacher,Q(1,5),201);
        var qb=await Call("POST",live+"/questions",teacher,Q(2,3),201);
        var qc=await Call("POST",live+"/questions",teacher,Q(3,2),201);
        var meta=await Call("GET",live,teacher);
        Check(N(meta,"totalPoints")==10 && N(meta,"questionsCount")==3,"Three questions worth 10 points");
        await Call("POST",begin,null,null,401,false);
        await Call("POST",begin,teacher,null,403,false);
        await Call("POST",begin,guest,null,403,false);
        await Call("GET",reportPath,student,null,403,false);
        await Call("GET",reportPath,other,null,403,false);
        var blank=await Call("GET",reportPath,teacher);
        Check(N(blank,"totalAttempts")==0 && N(blank,"totalStudents")==0 &&
            N(blank,"averageScore")==0 && blank["results"]!.AsArray().Count==0,"Empty report");

        Console.WriteLine("SECTION  Start, resume, isolation and saved answers");
        var started=await Call("POST",begin,student);
        var aid=S(started,"attemptId");
        var current="Attempts/"+aid;
        var put=current+"/answers";
        var finish=current+"/submit";
        var resultUrl=current+"/result";
        Check(Flag(started,"isResumed",false) && N(started,"attemptNumber")==1 &&
            N(started,"maxAttempts")==2 && N(started,"remainingSeconds")>0 &&
            N(started,"remainingSeconds")<=1800,"First attempt with server timer");
        Check(Private(started) && started["questions"]!.AsArray().Count==3 &&
            started["questions"]![0]!["options"]!.AsArray().Count==2 &&
            N(started,"answeredQuestions")==0,"Questions delivered without answer key");
        await Call("PUT",live,teacher,new {
            title="Weighted quiz",startTime=opened,endTime=closing,durationInMinutes=25,maxAttempts=2
        },400,false);
        await Call("GET",resultUrl,student,null,400,false);
        await Call("POST","Enrollments/join",guest,new {joinCode});
        await Call("GET",current,guest,null,403,false);
        await Call("PUT",put,guest,Answer(qa,true),403,false);
        await Call("POST",finish,guest,null,403,false);
        await Call("PUT",put,student,new {questionId=S(qa,"id"),selectedOptionId=OptionId(qb,true)},400,false);
        await Call("PUT",put,student,Answer(first,true),400,false);
        var save1=await Call("PUT",put,student,Answer(qa,false));
        Check(Flag(save1,"isUpdated",false) && N(save1,"answeredQuestions")==1 && Private(save1),"First save");
        var save2=await Call("PUT",put,student,Answer(qa,true));
        Check(Flag(save2,"isUpdated",true) && N(save2,"answeredQuestions")==1 &&
            N(save2,"remainingQuestions")==2,"Change answer without duplicating it");
        await Call("PUT",put,student,Answer(qb,false));
        var restored=await Call("GET",current,student);
        var resumed=await Call("POST",begin,student);
        foreach(var view in new[]{restored,resumed})
        {
            var rows=view["questions"]!.AsArray();
            Check(S(view,"attemptId")==aid && Flag(view,"isResumed",true) &&
                S(view,"expiresAt")==S(started,"expiresAt") && N(view,"answeredQuestions")==2 &&
                N(view,"remainingQuestions")==1 && Private(view) &&
                rows[0]!["selectedOptionId"]?.ToString()==OptionId(qa,true) &&
                rows[1]!["selectedOptionId"]?.ToString()==OptionId(qb,false) &&
                rows[2]!["selectedOptionId"]==null,"Restore answers and preserve original deadline");
        }
        var aidGuid=Guid.Parse(aid);
        Check(await db.AttemptAnswers.AsNoTracking().CountAsync(a=>a.AttemptId==aidGuid)==2,
            "Exactly two saved rows for two answered questions");

        Console.WriteLine("SECTION  Weighted grading, repeat submission, reports and maximum attempts");
        var grade=await Call("POST",finish,student);
        Check(N(grade,"score")==5 && N(grade,"percentage")==50 && N(grade,"totalPoints")==10 &&
            N(grade,"correctAnswers")==1 && N(grade,"wrongAnswers")==1 &&
            N(grade,"unansweredQuestions")==1 && Flag(grade,"isTimeExpired",false),
            "5/10: one correct, one wrong, one skipped");
        var repeat=await Call("POST",finish,student);
        var result=await Call("GET",resultUrl,student);
        Check(new[]{repeat,result}.All(x=>S(x,"submittedAt")==S(grade,"submittedAt") && N(x,"score")==5),
            "Repeated submission preserves timestamp and score");
        await Call("GET",resultUrl,guest,null,403,false);
        await Call("PUT",put,student,Answer(qb,true),400,false);
        await Call("GET",current,student,null,400,false);
        var next=await Call("POST",begin,student);
        Check(N(next,"attemptNumber")==2 && N(next,"answeredQuestions")==0 &&
            S(next,"attemptId")!=aid,"New attempt starts with no saved answers");
        var nextPath="Attempts/"+S(next,"attemptId");
        foreach(var question in new[]{qa,qb,qc})
            await Call("PUT",nextPath+"/answers",student,Answer(question,true));
        var perfect=await Call("POST",nextPath+"/submit",student);
        Check(N(perfect,"score")==10 && N(perfect,"percentage")==100,"Full marks");
        await Call("POST",begin,student,null,400,false);
        var history=(await Call("GET","Attempts/my-results",student)).AsArray();
        Check(history.Count==2 && history.Any(x=>S(x!,"attemptId")==aid && N(x!,"score")==5) &&
            history.Any(x=>S(x!,"attemptId")==S(next,"attemptId") && N(x!,"percentage")==100),"Both results in student history");
        Check((await Call("GET","Attempts/my-results",guest)).AsArray().Count==0,"No other student's results in history");
        var report=await Call("GET",reportPath,teacher);
        Check(N(report,"totalStudents")==1 && N(report,"totalAttempts")==2 &&
            N(report,"highestScore")==10 && N(report,"lowestScore")==5 &&
            N(report,"averageScore")==7.5 && N(report,"averagePercentage")==75 &&
            report["results"]!.AsArray().Count==2,"Report counts attempts separately from students");
        await Call("DELETE",live,teacher,null,400,false);

        Console.WriteLine("SECTION  Concurrent start, cutoff and background submission");
        // Do not use Call in parallel: it owns the shared phase and counters.
        async Task<string?> ParallelStart()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,begin);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",guest);
            using var response=await http.SendAsync(request);
            if((int)response.StatusCode!=200) return null;
            return JsonNode.Parse(await response.Content.ReadAsStringAsync())?["attemptId"]?.ToString();
        }
        phase="Two concurrent starts by the second student";
        var ids=await Task.WhenAll(ParallelStart(),ParallelStart());
        var liveId=Guid.Parse(S(meta,"id"));
        Check(ids[0]!=null && ids[0]==ids[1] &&
            await db.Attempts.AsNoTracking().CountAsync(a=>a.QuizId==liveId)==3,
            "Two concurrent starts share one attempt");
        var timed=await Call("POST",begin,guest);
        var tid=Guid.Parse(S(timed,"attemptId"));
        var timedPath="Attempts/"+tid;
        await Call("PUT",timedPath+"/answers",guest,Answer(qb,true));
        phase="Move only the temporary attempt start into the past";
        var earlier=DateTime.UtcNow.AddMinutes(-31);
        var changed=await db.Attempts.Where(a=>a.Id==tid && a.SubmittedAt==null)
            .ExecuteUpdateAsync(b=>b.SetProperty(a=>a.StartedAt,earlier));
        Check(changed==1,"Simulated elapsed time for the background job");
        // A late save must fail. No result/submit request is made before the database check.
        await Call("PUT",timedPath+"/answers",guest,Answer(qa,true),400,false);
        phase="Background service did not finish";
        Console.WriteLine("WAIT  Polling temporary SQL database for up to 70 seconds");
        var watch=System.Diagnostics.Stopwatch.StartNew();
        Attempt? expired=null;
        while(watch.Elapsed<TimeSpan.FromSeconds(70))
        {
            expired=await db.Attempts.AsNoTracking().SingleAsync(a=>a.Id==tid);
            if(expired.SubmittedAt.HasValue) break;
            await Task.Delay(1000);
        }
        Check(expired?.SubmittedAt!=null && expired.Score==3 &&
            Math.Abs((expired.SubmittedAt.Value-expired.StartedAt).TotalSeconds-1800)<1,
            "Worker finalized saved answers at the deadline without a result request");
        if(expired?.SubmittedAt!=null)
        {
            var autoGrade=await Call("GET",timedPath+"/result",guest);
            Check(Flag(autoGrade,"isTimeExpired",true) && N(autoGrade,"percentage")==30 &&
                N(autoGrade,"unansweredQuestions")==2,"Expired result is 3/10");
            var combined=await Call("GET",reportPath,teacher);
            Check(N(combined,"totalStudents")==2 && N(combined,"totalAttempts")==3 &&
                N(combined,"averageScore")==6 && N(combined,"averagePercentage")==60,
                "Report includes the automatically graded attempt");
        }

        var closeAt=DateTime.UtcNow.AddMinutes(5);
        var shortQuiz=await NewQuiz("Course cutoff",opened,closeAt,1);
        await Call("POST",shortQuiz+"/questions",teacher,Q(1,1),201);
        var shortStart=await Call("POST",shortQuiz+"/start",student);
        Check(Math.Abs((DateTimeOffset.Parse(S(shortStart,"expiresAt")).UtcDateTime-closeAt).TotalSeconds)<1 &&
              N(shortStart,"remainingSeconds")<=301,"Quiz end caps the 30-minute timer");
        var zero=await Call("POST","Attempts/"+S(shortStart,"attemptId")+"/submit",student);
        Check(N(zero,"score")==0 && N(zero,"unansweredQuestions")==1 &&
            N(zero,"percentage")==0,"Empty submission is graded zero");
        await Call("POST",shortQuiz+"/start",student,null,400,false);
        Console.WriteLine($"ATTEMPTS   {passed-originalPass} passed | {failed-originalFail} failed");
        Console.WriteLine("SECTION  PassingScore");
        var passBefore = passed;
        var failBefore = failed;
        static bool Outcome(JsonNode row,int cutoff,bool success) =>
            N(row,"passingScore")==cutoff && Flag(row,"isPassed",success) &&
            row["status"]?.ToString()==(success?"Passed":"Failed");
        Check(N(meta,"passingScore")==50 && Outcome(grade,50,true) && Outcome(zero,50,false),
            "Default 50 percent, equality and empty submission");
        Check(N(blank,"passedStudents")==0 && N(blank,"failedStudents")==0 &&
            N(blank,"passRate")==0,"Empty report has zero pass rate");
        object Policy(int cutoff) => new {
            title="Pass threshold",startTime=opened,endTime=closing,
            durationInMinutes=30,maxAttempts=2,passingScore=cutoff
        };
        foreach(var invalidCutoff in new[]{0,101})
            await Call("POST",quizzes,teacher,Policy(invalidCutoff),400,false);
        var policyQuiz=await Call("POST",quizzes,teacher,Policy(70));
        Check(N(policyQuiz,"passingScore")==70,"Custom passing score on creation");
        var policyPath="Quizzes/"+S(policyQuiz,"id");
        var updatedPolicy=await Call("PUT",policyPath,teacher,Policy(60));
        Check(N(updatedPolicy,"passingScore")==60,"Change threshold before attempts");
        var keepPolicy=await Call("PUT",policyPath,teacher,new {
            title="Pass threshold",startTime=opened,endTime=closing,durationInMinutes=30,maxAttempts=2
        });
        Check(N(keepPolicy,"passingScore")==60,"Omitted threshold retains prior value");
        var six=await Call("POST",policyPath+"/questions",teacher,Q(1,6),201);
        var four=await Call("POST",policyPath+"/questions",teacher,Q(2,4),201);
        async Task<string> TestGrade(string who,JsonNode answered,int expectedScore,bool success)
        {
            var entry=await Call("POST",policyPath+"/start",who);
            Check(N(entry,"passingScore")==60,"Threshold visible at start");
            var key=S(entry,"attemptId");
            var route="Attempts/"+key;
            await Call("PUT",route+"/answers",who,Answer(answered,true));
            var graded=await Call("POST",route+"/submit",who);
            Check(N(graded,"score")==expectedScore && Outcome(graded,60,success),
                $"Score {expectedScore}/10 with threshold 60");
            var readBack=await Call("GET",route+"/result",who);
            Check(Outcome(readBack,60,success),"Result agrees with submission");
            return key;
        }
        var lowId=await TestGrade(student,four,4,false);
        await Call("PUT",policyPath,teacher,Policy(40),400,false);
        var unchanged=await Call("GET",policyPath,teacher);
        Check(N(unchanged,"passingScore")==60,"Threshold remains locked after first attempt");
        var equalId=await TestGrade(student,six,6,true);
        var failedId=await TestGrade(guest,four,4,false);
        var records=(await Call("GET","Attempts/my-results",student)).AsArray();
        bool Line(JsonArray rows,string key,bool success) =>
            rows.Any(x=>x?["attemptId"]?.ToString()==key && Outcome(x!,60,success));
        Check(Line(records,lowId,false) && Line(records,equalId,true),"History keeps each attempt's status");
        var summary=await Call("GET",policyPath+"/results",teacher);
        Check(N(summary,"passingScore")==60 && N(summary,"totalStudents")==2 &&
            N(summary,"totalAttempts")==3 && N(summary,"passedStudents")==1 &&
            N(summary,"failedStudents")==1 && N(summary,"passRate")==50,
            "One passed and one failed student across three attempts");
        var lines=summary["results"]!.AsArray();
        Check(Line(lines,lowId,false) && Line(lines,equalId,true) && Line(lines,failedId,false),
            "Report shows every attempt with its individual status");
        Console.WriteLine($"PASSING   {passed-passBefore} passed | {failed-failBefore} failed");
    }
    finally
    {
        await app.StopAsync();
    }

}
catch(Exception ex)
{
    Console.WriteLine("BLOCKED  " + phase + " | " + ex.GetBaseException().Message.Replace(password,"[hidden]"));
    failed++;
}
finally
{
    if (created)
    {
        try
        {
            await using var cleanup = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(connection).Options);
            if (cleanup.Database.GetDbConnection().Database == dbName)
                await cleanup.Database.EnsureDeletedAsync();
        }
        catch { Console.WriteLine("Cleanup incomplete for temporary database "+dbName); failed++; }
    }
    else Console.WriteLine("If setup stopped during migration, check LocalDB for "+dbName);
}
Console.WriteLine($"RESULT   {passed} passed | {failed} failed or blocked");
return failed==0 ? 0 : 1;
