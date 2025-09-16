using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintJob_Service
{
    public record PrintJobMessageDto
    {
        public Guid JobId { get; init; }
        public string Email { get; init; } = null!;
        public string PrintBody { get; init; } = null!;
        public DateTimeOffset CreatedAt { get; init; }
    }

}
