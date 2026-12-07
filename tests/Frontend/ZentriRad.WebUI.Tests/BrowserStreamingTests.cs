using System.Net;
using System.Net.Http.Headers;
using System.Text;
using ZentriRad.WebUI.Client;

namespace ZentriRad.WebUI.Tests;

public class BrowserStreamingTests
{
    [Test]
    public async Task ShouldDeserializeAResponseThatOnlySupportsAsyncReads()
    {
        using var transport = new TestTransport
        {
            Respond = _ =>
            {
                var content = new StreamContent(new AsyncOnlyStream(Encoding.UTF8.GetBytes(
                    "[{\"id\":1,\"title\":\"Compras\",\"totalItems\":3,\"completedItems\":2}]")));
                content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            }
        };
        using var http = new HttpClient(transport);
        var client = new ZentriRadApiClient("https://api.test", http);

        var lists = await client.GetTodoListsAsync();

        var list = lists.Single();
        Assert.That(list.Title, Is.EqualTo("Compras"));
        Assert.That(list.CompletedItems, Is.EqualTo(2));
    }

    private sealed class AsyncOnlyStream(byte[] bytes) : Stream
    {
        private readonly MemoryStream _inner = new(bytes);
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException("Synchronous reads are not supported.");
        public override int Read(Span<byte> buffer) => throw new NotSupportedException("Synchronous reads are not supported.");
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token) => _inner.ReadAsync(buffer, offset, count, token);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default) => _inner.ReadAsync(buffer, token);
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) _inner.Dispose(); base.Dispose(disposing); }
    }
}
