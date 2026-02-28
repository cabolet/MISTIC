# Copilot Instructions

## Project Guidelines
- SQL naming convention: Functions should be prefixed with 'fun_' (not 'fn_'). Example: fun_HOR_ConvertDecimalToCoordinate, not fn_HOR_ConvertDecimalToCoordinate
- No hardcoded SQL queries in C# code. Always use stored procedures instead of inline SQL strings.
- No client-side or C# fallback code for data that must come from stored procedures. If a stored procedure does not return the expected data, throw an exception so the stored procedure can be fixed. Never silently substitute hardcoded values, default strings, or fallback symbols in C# or JavaScript.