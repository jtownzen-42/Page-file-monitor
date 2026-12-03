using System;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace PagefileMonitor
{
    public static class PipeProtocol
    {
        public const string Name="PagefileMonitor.v1";
        public const int RequestTimeoutMs=10000;
        // Settings commands read WMI, write backups and read the configuration back. On a slow or busy PC that can take
        // longer than a status poll, and a client that gave up early would report failure for a change that was made.
        public const int ChangeTimeoutMs=180000;
        static async Task ReadExact(Stream stream,byte[] bytes,int timeoutMs)
        {
            int offset=0;
            while(offset<bytes.Length)
            {
                var read=stream.ReadAsync(bytes,offset,bytes.Length-offset);
                if(await Task.WhenAny(read,Task.Delay(timeoutMs))!=read)throw new TimeoutException("Local request timed out");
                int count=await read;if(count==0)throw new EndOfStreamException();offset+=count;
            }
        }
        public static async Task<string> Read(Stream stream,int maximum,int timeoutMs=RequestTimeoutMs)
        {
            var length=new byte[4];await ReadExact(stream,length,timeoutMs);int n=BitConverter.ToInt32(length,0);
            if(n<0 || n>maximum)throw new InvalidDataException("Invalid local message length");
            var bytes=new byte[n];await ReadExact(stream,bytes,timeoutMs);return Encoding.UTF8.GetString(bytes);
        }
        public static async Task Write(Stream stream,string value)
        {
            byte[] bytes=Encoding.UTF8.GetBytes(value);if(bytes.Length>8*1024*1024)throw new InvalidDataException("Message too large");
            byte[] length=BitConverter.GetBytes(bytes.Length);
            await WithTimeout(stream.WriteAsync(length,0,length.Length));await WithTimeout(stream.WriteAsync(bytes,0,bytes.Length));await WithTimeout(stream.FlushAsync());
        }
        static async Task WithTimeout(Task task)
        {if(await Task.WhenAny(task,Task.Delay(10000))!=task)throw new TimeoutException("Local response timed out");await task;}
        public static Reply Send(Request request)
        {
            using(var pipe=new NamedPipeClientStream(".",Name,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Impersonation))
            {
                pipe.Connect(2500);
                Write(pipe,Json.Write(request)).GetAwaiter().GetResult();
                int wait=Security.Mutating(request.Command)?ChangeTimeoutMs:RequestTimeoutMs;
                var text=Read(pipe,8*1024*1024,wait).GetAwaiter().GetResult();
                return Json.Read<Reply>(text);
            }
        }
    }
}
