using Gachnang.Core.Problems;
using MvcProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="Problem" />.</summary>
public static class ProblemExtensions
{
    /// <summary>Converts a <see cref="Problem" /> instance into a <see cref="ProblemDetails" /> object.</summary>
    /// <param name="problem">The <see cref="Problem" /> instance to convert into a <see cref="ProblemDetails" /> object.</param>
    public static MvcProblemDetails ToProblemDetails(this Problem problem)
    {
        // create the right type of ProblemDetails.
        // "InstanceType" is the magic property that will be used to determine the type of ProblemDetails to create
        // when deserializing the Problem: Problem is equal to ProblemDetails
        MvcProblemDetails problemDetails;
        if (problem is ValidationProblem validationProblem)
        {
            problemDetails = new ValidationProblemDetails(validationProblem.Errors)
            {
                InstanceType = problem.InstanceType,
                Title = problem.Title,
                Detail = problem.Detail,
                Status = problem.Status,
                Extensions = problem.Extensions.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value,
                    StringComparer.Ordinal),
            };
        }
        else
        {
            problemDetails = new ProblemDetails
            {
                InstanceType = problem.InstanceType,
                Title = problem.Title,
                Detail = problem.Detail,
                Status = problem.Status,
                Extensions = problem.Extensions.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value,
                    StringComparer.Ordinal),
            };
        }

        // add values explicit defined in problem
        if (problem is ForbiddenProblem forbiddenProblem)
        {
            problemDetails.Extensions.Add(
                nameof(ForbiddenProblem.MissingRight).LowercaseFirstLetter(),
                forbiddenProblem.MissingRight);
        }

        return problemDetails;
    }
}
