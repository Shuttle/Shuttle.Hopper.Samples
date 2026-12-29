using Shuttle.Hopper;

namespace Endpoint;

public class TextMessageHandler : IMessageHandler<TextMessage>
{
    public Task HandleAsync(TextMessage message, CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[received] : {message.Text}");

        return Task.CompletedTask;
    }
}
