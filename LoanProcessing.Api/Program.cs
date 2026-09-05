using System.Text.Json.Serialization;
using LoanProcessing.Api.Middleware;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Infrastructure;
using Microsoft.OpenApi.Models;

namespace LoanProcessing.Api;

public class Program
{
    public static void Main(string[] args)
    {
        
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Loan Processing API",
                Version = "v1",
                Description = "Demo API for loan application and loan contract processing"
            });
        });

        // Application services
        builder.Services.AddScoped<ILoanApplicationHandler, LoanApplicationHandler>();
        builder.Services.AddScoped<ILoanContractHandler, LoanContractHandler>();

        // Infrastructure: DbContext, repositories, UnitOfWork
        builder.Services.AddLoanProcessingInfrastructure(builder.Configuration);

        var app = builder.Build();
        app.UseMiddleware<RequestLoggingMiddleware>(); 
        app.UseMiddleware<ExceptionHandlingMiddleware>(); 
        
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();

        app.MapControllers();

        app.Run();
    }
}