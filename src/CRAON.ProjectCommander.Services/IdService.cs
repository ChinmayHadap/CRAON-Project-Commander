using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.Services;

public class IdService : IIdService
{
    private readonly AppDbContext _context;

    public IdService(AppDbContext context)
    {
        _context = context;
    }

    public string NextProjectId()
    {
        return GetNextId("PROJECT", "PR-{0:D4}");
    }

    public string NextTaskId()
    {
        return GetNextId("TASK", "TC-{0:D4}");
    }

    public string NextActivityId()
    {
        return GetNextId("ACTIVITY", "AC-{0:D6}");
    }

    private string GetNextId(string key, string format)
    {
        var sequence = _context.IdSequences.FirstOrDefault(x => x.Key == key);
        
        if (sequence == null)
        {
            sequence = new IdSequence { Key = key, NextValue = 1 };
            _context.IdSequences.Add(sequence);
        }

        var id = string.Format(format, sequence.NextValue);
        sequence.NextValue++;
        _context.SaveChanges();

        return id;
    }
}
