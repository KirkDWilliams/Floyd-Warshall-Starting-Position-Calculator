using MapSearch;

Loaders.Start();
           
var isRunning = true;

while (isRunning)
{
    isRunning = OptimizedStart.Run();
    Console.Clear();
}