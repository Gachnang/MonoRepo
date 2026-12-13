using System.Text.Json;
using System.Text.Json.Serialization;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Core.Serialization;

/// <summary>
///     A <see cref="JsonConverterFactory" /> that lets System.Text.Json construct a <see cref="Result{TValue,TProblem}" />
///     from either state of the underlying HTTP response body:
///     <list type="bullet">
///         <item>success (2xx) - the raw value JSON is wrapped into a successful result.</item>
///         <item>failure (4xx/5xx) - an RFC7807 problem JSON is wrapped into a faulted result.</item>
///     </list>
///     Because System.Text.Json has no access to the HTTP status code, the two shapes are told apart by inspecting the
///     payload: every serialized <see cref="Problems.Problem" /> carries its polymorphic type discriminator property (
///     <c>instanceType</c>) while a plain value does not.
/// </summary>
public class ResultJsonConverterFactory : JsonConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert)
    {
        if (typeToConvert.IsGenericType)
        {
            Type[] arguments = typeToConvert.GetGenericArguments();
            if (arguments.Length == 2 &&
                arguments[1].IsAssignableTo(typeof(Problem)) &&
                typeToConvert.GetGenericTypeDefinition() == typeof(Result<,>))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        Type[] arguments = typeToConvert.GetGenericArguments();
        return (JsonConverter)Activator.CreateInstance(
            typeof(ResultJsonConverter<,>).MakeGenericType(arguments[0], arguments[1]))!;
    }

    /// <summary>The closed-generic converter for a concrete <see cref="Result{TValue,TProblem}" />.</summary>
    private sealed class ResultJsonConverter<TValue, TProblem> : JsonConverter<Result<TValue, TProblem>>
        where TProblem : Problem
    {
        public override Result<TValue, TProblem> Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            using JsonDocument document = JsonDocument.ParseValue(ref reader);
            JsonElement root = document.RootElement;

            if (IsProblemShape(root))
            {
                return root.Deserialize<TProblem>(options)!;
            }

            return root.Deserialize<TValue>(options)!;
        }

        public override void Write(Utf8JsonWriter writer, Result<TValue, TProblem> value, JsonSerializerOptions options)
        {
            if (value.IsSuccess)
            {
                if (value.Value is null)
                {
                    writer.WriteNullValue();
                    return;
                }

                JsonSerializer.Serialize<TValue>(writer, value.Value, options);
                return;
            }

            if (value.Problem is null)
            {
                writer.WriteNullValue();
                return;
            }

            JsonSerializer.Serialize(writer, value.Problem, options);
        }

        /// <summary>Determines whether the payload looks like a serialized problem rather than a plain value.</summary>
        private static bool IsProblemShape(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            bool hasType = false;
            bool hasStatus = false;
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (property.Name.Equals(nameof(Problem.InstanceType), StringComparison.OrdinalIgnoreCase))
                {
                    hasType = true;
                }
                else if (property.Name.Equals(nameof(Problem.Status), StringComparison.OrdinalIgnoreCase))
                {
                    hasStatus = true;
                }

                if (hasType && hasStatus)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
