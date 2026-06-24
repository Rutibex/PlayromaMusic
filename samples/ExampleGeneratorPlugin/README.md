# External generator plugin example

This project references only `PlayromaMusic.Core`. It demonstrates all that is required to extend the application without modifying its source:

1. Implement `IMusicGeneratorPlugin`, `IStylePackSourcePlugin`, or `INeuralSequenceModel`.
2. Build the class library.
3. Copy the resulting DLL beside the application in `Plugins`, or to `Documents/PlayromaMusic/Plugins`.
4. Press **F5**, choose **Reload extension DLLs**, then open **F4** to see any supplied styles.

The sample style `example-echo-pop` inherits the built-in `pop-modern` pack and changes only its lead role to `example.echo-lead`.
