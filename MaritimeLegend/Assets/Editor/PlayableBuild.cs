namespace MaritimeLegend.Editor {
public static class PlayableBuild {
 public static void VerifyAndPackage(){TradeSessionChecks.Run();PlayableChecks.Run();DomainChecks.Run();BuildGame.PackageVerified();}
 public static void Run(){CoastalCityModelExport.PrepareCityDefinitions();TradeSessionChecks.Run();PlayableChecks.Run();PlayableCityArt.Run();BuildGame.Build();}
}
}
