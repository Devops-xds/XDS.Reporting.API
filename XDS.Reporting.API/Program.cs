using XDS.Reporting.API.Application.Interfaces;
using XDS.Reporting.API.Application.Services;
using XDS.Reporting.API.Infrastructure.Data;

var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ========================
// CORS – Only frontend origins
// ========================
builder.Services.AddCors(options =>
{
    options.AddPolicy(MyAllowSpecificOrigins, policy =>
    {
        policy.WithOrigins(
                "http://localhost:8080",
                "http://127.0.0.1:8080",
                "http://192.168.1.83:8080",
                "http://localhost:5173",
                "http://127.0.0.1:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
// ========================
// CORS – Accepte vraiment TOUS les domaines (développement uniquement)
// ========================
//builder.Services.AddCors(options =>
//{
//    options.AddPolicy(MyAllowSpecificOrigins, policy =>
//    {
//        policy.SetIsOriginAllowed(_ => true)  // Autorise tous les domaines
//              .AllowAnyHeader()
//              .AllowAnyMethod()
//              .AllowCredentials();
//    });
//});

builder.Services.AddSingleton<DapperContext>();
builder.Services.AddScoped<IReportService, ReportService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthorization();

var app = builder.Build();

// ========================
// Middleware pipeline – CRITICAL ORDER
// ========================
app.UseHttpsRedirection();
app.UseRouting();

app.UseCors(MyAllowSpecificOrigins);  // Must be here

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();





//using Microsoft.AspNetCore.Authentication.JwtBearer;
//using Microsoft.IdentityModel.Tokens;
//using System.Text;
//using XDS.Reporting.API.Application.Interfaces;
//using XDS.Reporting.API.Application.Services;
//using XDS.Reporting.API.Infrastructure.Data;

//var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";
//var builder = WebApplication.CreateBuilder(args);

//// Ajouter les services
//builder.Services.AddDistributedMemoryCache();
//builder.Services.AddSession(options =>
//{
//    options.IdleTimeout = TimeSpan.FromMinutes(10);
//    options.Cookie.HttpOnly = true;
//    options.Cookie.IsEssential = true;
//});

//// ========================
//// 1. CORS – ORIGINES DU FRONT-END (pas de l’API !)
//// ========================
//// Add CORS services
//builder.Services.AddCors(options =>
//{
//    options.AddPolicy(name: MyAllowSpecificOrigins,
//                      policy =>
//                      {
//                          policy.WithOrigins("http://localhost:8080",
//                                              "http://192.168.1.2:8080",
//                                              "http://localhost:5173",
//                                              "http://192.168.1.2:5128",
//                                              "http://localhost:5128")
//                          .AllowAnyHeader()
//                          .AllowAnyMethod()
//                          .AllowCredentials();
//                      });
//});

//// Dapper + Services
//builder.Services.AddSingleton<DapperContext>();
//builder.Services.AddScoped<IReportService, ReportService>();


//builder.Services.AddControllers();
//builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();

//builder.Services.AddAuthorization();

//var app = builder.Build();

//app.UseHttpsRedirection();
//app.UseRouting();

//app.UseCors(MyAllowSpecificOrigins);
//app.UseSession(); // indispensable !

//app.UseAuthentication();                   // JWT
//app.UseAuthorization();

//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//}
//else
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//}
////app.UseSession(); // indispensable !
//app.MapControllers();

//app.Run();
//using XDS.Reporting.API.Application.Interfaces;
//using XDS.Reporting.API.Application.Services;
//using XDS.Reporting.API.Infrastructure.Data;

//var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";

//var builder = WebApplication.CreateBuilder(args);

//// Services
//builder.Services.AddDistributedMemoryCache();
//builder.Services.AddSession(options =>
//{
//    options.IdleTimeout = TimeSpan.FromMinutes(10);
//    options.Cookie.HttpOnly = true;
//    options.Cookie.IsEssential = true;
//});

//// ========================
//// CORS – Only frontend origins
//// ========================
//builder.Services.AddCors(options =>
//{
//    options.AddPolicy(MyAllowSpecificOrigins, policy =>
//    {
//        policy.WithOrigins(
//                "http://localhost:8080",
//                "http://127.0.0.1:8080",
//                "http://192.168.1.2:8080",
//                "http://localhost:5173",
//                "http://127.0.0.1:5173"
//            )
//            .AllowAnyHeader()
//            .AllowAnyMethod()
//            .AllowCredentials();
//    });
//});
//// ========================
//// CORS – Accepte vraiment TOUS les domaines (développement uniquement)
//// ========================
////builder.Services.AddCors(options =>
////{
////    options.AddPolicy(MyAllowSpecificOrigins, policy =>
////    {
////        policy.SetIsOriginAllowed(_ => true)  // Autorise tous les domaines
////              .AllowAnyHeader()
////              .AllowAnyMethod()
////              .AllowCredentials();
////    });
////});

//builder.Services.AddSingleton<DapperContext>();
//builder.Services.AddScoped<IReportService, ReportService>();

//builder.Services.AddControllers();
//builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();
//builder.Services.AddAuthorization();

//var app = builder.Build();

//// ========================
//// Middleware pipeline – CRITICAL ORDER
//// ========================
//app.UseHttpsRedirection();
//app.UseRouting();

//app.UseCors(MyAllowSpecificOrigins);  // Must be here

//app.UseSession();
//app.UseAuthentication();
//app.UseAuthorization();

//app.UseSwagger();
//app.UseSwaggerUI();

//app.MapControllers();

//app.Run();





////using Microsoft.AspNetCore.Authentication.JwtBearer;
////using Microsoft.IdentityModel.Tokens;
////using System.Text;
////using XDS.Reporting.API.Application.Interfaces;
////using XDS.Reporting.API.Application.Services;
////using XDS.Reporting.API.Infrastructure.Data;

////var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";
////var builder = WebApplication.CreateBuilder(args);

////// Ajouter les services
////builder.Services.AddDistributedMemoryCache();
////builder.Services.AddSession(options =>
////{
////    options.IdleTimeout = TimeSpan.FromMinutes(10);
////    options.Cookie.HttpOnly = true;
////    options.Cookie.IsEssential = true;
////});

////// ========================
////// 1. CORS – ORIGINES DU FRONT-END (pas de l’API !)
////// ========================
////// Add CORS services
////builder.Services.AddCors(options =>
////{
////    options.AddPolicy(name: MyAllowSpecificOrigins,
////                      policy =>
////                      {
////                          policy.WithOrigins("http://localhost:8080",
////                                              "http://192.168.1.2:8080",
////                                              "http://localhost:5173",
////                                              "http://192.168.1.2:5128",
////                                              "http://localhost:5128")
////                          .AllowAnyHeader()
////                          .AllowAnyMethod()
////                          .AllowCredentials();
////                      });
////});

////// Dapper + Services
////builder.Services.AddSingleton<DapperContext>();
////builder.Services.AddScoped<IReportService, ReportService>();


////builder.Services.AddControllers();
////builder.Services.AddEndpointsApiExplorer();
////builder.Services.AddSwaggerGen();

////builder.Services.AddAuthorization();

////var app = builder.Build();

////app.UseHttpsRedirection();
////app.UseRouting();

////app.UseCors(MyAllowSpecificOrigins);
////app.UseSession(); // indispensable !

////app.UseAuthentication();                   // JWT
////app.UseAuthorization();

////if (app.Environment.IsDevelopment())
////{
////    app.UseSwagger();
////    app.UseSwaggerUI();
////}
////else
////{
////    app.UseSwagger();
////    app.UseSwaggerUI();
////}
//////app.UseSession(); // indispensable !
////app.MapControllers();

////app.Run();