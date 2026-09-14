# Naming system

- **Pascal Case:** PascalCase
- **Camel Case:** camelCase
- **Snake Case**: snake_case

## File naming

Every file and class should be named using *Pascal Case*.

## In-file naming

- Function:
	- Public function: *Pascal Case* (C# standard exception)
	- Private/protected function: *Pascal Case*
- Variable:
	- Public property: *Pascal Case* (C# standard exception)
	- Private/protected field: *Camel Case* with `_` prefix
	- Local variable, parameter: *Camel Case*
	- Pre-defined/constant values: `k_` prefix and *Pascal Case*

# Folder structures

- All codes will be located inside `Assets/Scripts`
- The codes will be store separately by it's class. e.g. `Assets/Scripts/Structures`.
- `Assets/Scripts/Utility` is the folder that can be used to store the codes that rather more reusable than the others.
- The 2D sprites will be stored on `Assets/Sprites` and the sub-folder system should be the same as coding.

# Agreement

- Try to reuse the old already written components to reduce redundancy of codes.
- Every name should have a clear indication of what it does.
- No *Magic number/strings*.
- If possible, try to keep the variable as *private*.
- Inside the code, you should have provided some short comments/doc string to describe what the following code does.
- If the variable/class or values started to bloat you should store these values separately as a new file (e.g. store animal type on a separate file).
- When naming interface, it will ALWAYS start with `I` (e.g. IGathering, IRemove).