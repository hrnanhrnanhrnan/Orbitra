namespace Orbitra.MinimalApiSample.Models;

internal sealed record UserModel(string UserName)
{
    public int Id { get; set; }
}
