// Comment/uncomment to toggle user debug mode
//#define USER_DEBUG
//#define ATLAS_PNGS // write each atlas layer as a png to the builder's temp folder

using Alloy.ContentBuilder;
using Alloy.ContentBuilder.Builders;

#if !USER_DEBUG
if (args.Length != 3) {
    throw new Exception("Wrong number of arguments");
}
#endif

#if USER_DEBUG
const string clientProjectPath = "E:\\Development\\Github\\AlloyClient\\AlloyClient"; // hard path to client project (NOT the main(sln) folder)
const string clientProjectBin = "bin\\Debug\\net10.0"; // client build output path
const string contentFolder = "Content"; // folder to read content from and write content to in bin path

args = [clientProjectPath, Path.Combine(clientProjectPath, clientProjectBin), contentFolder];
#endif

ContentPaths.Init(args[0], args[1], args[2]);

#if ATLAS_PNGS
AtlasBuilder.WriteLayerPngs = true;
#endif

ContentState.Init();

Builder.Run();

ContentState.RemoveStaleOutputs(ContentPaths.Output);

Builder.Copy(ContentPaths.Output, ContentPaths.Client);

ContentState.SaveHashes();

FbxBuilder.Dispose();