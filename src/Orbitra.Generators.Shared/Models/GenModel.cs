using System.Collections.Generic;

namespace Orbitra.Generators.Shared.Models;

internal sealed class GenModel(
    List<Entry> commands,
    List<Entry> queries,
    List<Entry> requests,
    List<HandlerEntry> handlerRegistrations,
    bool hasBehaviour)
{
    public List<Entry> Commands = commands;
    public List<Entry> Queries = queries;
    public List<Entry> Requests = requests;
    public List<HandlerEntry> HandlerRegistrations = handlerRegistrations;
    public bool HasBehaviour = hasBehaviour;
}
