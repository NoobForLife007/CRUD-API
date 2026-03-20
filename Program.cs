using Microsoft.AspNetCore.Mvc;
//using Microsoft.OpenApi.Models;
using System.Collections.Generic;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register repository
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

var usersGroup = app.MapGroup("/api/users").WithTags("Users");

// GET: all users
usersGroup.MapGet("/", ([FromServices] IUserRepository repo) =>
{
    var users = repo.GetAll();
    return Results.Ok(users);
})
.WithName("GetUsers")
.Produces<IEnumerable<UserDto>>(StatusCodes.Status200OK);

// GET: user by id
usersGroup.MapGet("/{id:int}", ([FromServices] IUserRepository repo, int id) =>
{
    var user = repo.GetById(id);
    return user is not null
        ? Results.Ok(user)
        : Results.NotFound($"User with id {id} not found.");
})
.WithName("GetUserById")
.Produces<UserDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

// POST: add new user
usersGroup.MapPost("/", ([FromServices] IUserRepository repo, UserDto user) =>
{
    if (string.IsNullOrWhiteSpace(user.FirstName) ||
        string.IsNullOrWhiteSpace(user.LastName) ||
        string.IsNullOrWhiteSpace(user.Email))
    {
        return Results.BadRequest("FirstName, LastName, and Email are required.");
    }

    var created = repo.Add(user);
    return Results.Created($"/api/users/{created.Id}", created);
})
.WithName("CreateUser")
.Produces<UserDto>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest);

// PUT: update existing user
usersGroup.MapPut("/{id:int}", ([FromServices] IUserRepository repo, int id, UserDto user) =>
{
    var updated = repo.Update(id, user);
    return updated is not null
        ? Results.Ok(updated)
        : Results.NotFound($"User with id {id} not found.");
})
.WithName("UpdateUser")
.Produces<UserDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

// DELETE: remove user by id
usersGroup.MapDelete("/{id:int}", ([FromServices] IUserRepository repo, int id) =>
{
    var deleted = repo.Delete(id);
    return deleted
        ? Results.NoContent()
        : Results.NotFound($"User with id {id} not found.");
})
.WithName("DeleteUser")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound);

app.Run();

public record UserDto(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    string Department
);

public interface IUserRepository
{
    IEnumerable<UserDto> GetAll();
    UserDto? GetById(int id);
    UserDto Add(UserDto user);
    UserDto? Update(int id, UserDto user);
    bool Delete(int id);
}

public class InMemoryUserRepository : IUserRepository
{
    private readonly List<UserDto> _users = new();
    private int _nextId = 1;

    public InMemoryUserRepository()
    {
        _users.Add(new UserDto(_nextId++, "Alice", "Johnson", "alice.johnson@techhive.com", "HR"));
        _users.Add(new UserDto(_nextId++, "Bob", "Smith", "bob.smith@techhive.com", "IT"));
    }

    public IEnumerable<UserDto> GetAll() => _users;

    public UserDto? GetById(int id) => _users.FirstOrDefault(u => u.Id == id);

    public UserDto Add(UserDto user)
    {
        var newUser = user with { Id = _nextId++ };
        _users.Add(newUser);
        return newUser;
    }

    public UserDto? Update(int id, UserDto user)
    {
        var existing = _users.FirstOrDefault(u => u.Id == id);
        if (existing is null) return null;

        var updated = user with { Id = id };
        var index = _users.IndexOf(existing);
        _users[index] = updated;
        return updated;
    }

    public bool Delete(int id)
    {
        var existing = _users.FirstOrDefault(u => u.Id == id);
        if (existing is null) return false;
        _users.Remove(existing);
        return true;
    }
}