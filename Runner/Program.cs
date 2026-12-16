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
    await db.Database.MigrateAsync();
    created = true;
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
        Check(code == expected, $"{phase} -> {code} (expected {expected})");
        if (required && code != expected) throw new Exception("Required setup or API step failed.");
        var text = await response.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(text) ? new JsonObject() : JsonNode.Parse(text) ?? new JsonObject();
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
    await app.StopAsync();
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
