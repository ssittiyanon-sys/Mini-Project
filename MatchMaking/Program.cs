using System.Text; // <--- [เพิ่มใหม่]
using MatchmakingAPI.Data;
using MatchmakingAPI.Helpers;
using MatchmakingAPI.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer; // <--- [เพิ่มใหม่]
using Microsoft.IdentityModel.Tokens; // <--- [เพิ่มใหม่]

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ลงทะเบียน Dependencies
builder.Services.AddScoped<DataContextDapper>();
builder.Services.AddScoped<MatchmakingHelper>();
builder.Services.AddScoped<AuthHelper>(); // <--- [เพิ่มใหม่]
builder.Services.AddSingleton(new BoundedCircularQueue<Player>(capacity: 10));

// <--- [เพิ่มใหม่] ตั้งค่า JWT Authentication (ย้ายมาจากที่วางผิดใน AuthHelper)
string? tokenKeyString = builder.Configuration.GetSection("AppSettings:TokenKey").Value;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenKeyString ?? "")),
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// [โค้ดเดิม] ยังไม่มีระบบยืนยันตัวตน
// app.MapControllers();

// [โค้ดใหม่] ต้องวาง UseAuthentication ก่อน UseAuthorization เสมอ
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();