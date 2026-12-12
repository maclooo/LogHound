using System;
using System.Collections.Generic;
using System.Text;




public record Finding(
    string Ip,
    int Count,
    DateTimeOffset First,
    DateTimeOffset Last
);

