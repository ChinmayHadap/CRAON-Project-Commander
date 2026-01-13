namespace CRAON.ProjectCommander.Core.Interfaces;

public interface IIdService
{
    string NextProjectId();
    string NextTaskId();
    string NextActivityId();
}
