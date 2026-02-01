using Microsoft.Agents.AI;
using Microsoft.Agents.AI.DurableTask;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace durable_agents_quickstart_dotnet
{
    public static class AgentOrchestration
    {
        // Define a strongly-typed response structure for agent outputs
        public sealed record TextResponse(string Text);

        [Function("agent_orchestration_workflow")]
        public static async Task<Dictionary<string, string>> AgentOrchestrationWorkflow(
            [OrchestrationTrigger] TaskOrchestrationContext context)
        {
            var input = context.GetInput<string>() ?? throw new ArgumentNullException(nameof(context), "Input cannot be null");

            // Step 1: Get the main agent's response
            DurableAIAgent mainAgent = context.GetAgent("MyDurableAgent");
            AgentResponse<TextResponse> mainResponse = await mainAgent.RunAsync<TextResponse>(input);
            string agentResponse = mainResponse.Result.Text;

            // Step 2: Fan out - get the translation agents and run them concurrently
            DurableAIAgent frenchAgent = context.GetAgent("FrenchTranslator");
            DurableAIAgent spanishAgent = context.GetAgent("SpanishTranslator");

            Task<AgentResponse<TextResponse>> frenchTask = frenchAgent.RunAsync<TextResponse>(agentResponse);
            Task<AgentResponse<TextResponse>> spanishTask = spanishAgent.RunAsync<TextResponse>(agentResponse);

            // Step 3: Wait for both translation tasks to complete (fan-in)
            await Task.WhenAll(frenchTask, spanishTask);

            // Get the translation results
            TextResponse frenchResponse = (await frenchTask).Result;
            TextResponse spanishResponse = (await spanishTask).Result;

            // Step 4: Combine results into a dictionary
            var result = new Dictionary<string, string>
            {
                ["original"] = agentResponse,
                ["french"] = frenchResponse.Text,
                ["spanish"] = spanishResponse.Text
            };

            return result;
        }
    }
}
