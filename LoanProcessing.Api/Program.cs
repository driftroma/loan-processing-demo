using System.Text.Json.Serialization;
using LoanProcessing.Api.ExceptionHandlers;
using LoanProcessing.Api.Middleware;
using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.LoanApplications;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Infrastructure;
using Microsoft.AspNetCore.Mvc;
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
            })
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var httpContext = context.HttpContext;
                    var problemDetails = new ValidationProblemDetails(context.ModelState)
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Validation error",
                        Type = "https://httpstatuses.com/400",
                        Instance = httpContext.Request.Path
                    };

                    problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

                    return new BadRequestObjectResult(problemDetails)
                    {
                        ContentTypes = { "application/problem+json" }
                    };
                };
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
        builder.Services.AddScoped<ILoanApplicationHandler, LoanApplicationService>();
        builder.Services.AddScoped<ILoanContractHandler, LoanContractService>();

        // Infrastructure: DbContext, repositories, UnitOfWork
        builder.Services.AddLoanProcessingInfrastructure(builder.Configuration);
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();
        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseMiddleware<RequestLoggingMiddleware>();
        
        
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