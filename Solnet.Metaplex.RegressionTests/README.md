# Offline regression tests

Run `dotnet run --project Solnet.Metaplex.RegressionTests/Solnet.Metaplex.RegressionTests.csproj` from the repository root with .NET 10.
These tests do not call an RPC endpoint.
The older `Solnet.Metaplex.Test` project targets .NET 5 and uses removed APIs; this project exercises the current library without changing those integration tests.
