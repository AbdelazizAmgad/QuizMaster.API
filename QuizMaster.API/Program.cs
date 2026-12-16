
using QuizMaster.API.Extensions;
using QuizMaster.API.Utilities.DbSeeding;

using Scalar.AspNetCore;

namespace QuizMaster.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddApplicationServices(
                builder.Configuration);

            var app = builder.Build();

            app.UseExceptionHandler();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.MapScalarApiReference();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            await IdentitySeeder.SeedRolesAsync(app.Services);

            await app.RunAsync();
        }
    }
}
