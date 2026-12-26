# Contributing

If you want to contribute, please feel free to fork and create a Pull-Request!

## Codestyle

- Use explicit types for your variables. This improves readability.
    - **DO**
      ```csharp
      Manga[] zyx = Object.GetAnotherThing(); //I can see that zyx is an Array, without digging through more code
      ```
    - **DO _NOT_**
      ```csharp
      var xyz = Object.GetSomething(); //What is xyz? An Array? A string? An object?
      ```

### Tests

Wherever possible add unit-tests (we are using xunit) for your code.
Each project has a corresponding `<name>.Tests` project.
