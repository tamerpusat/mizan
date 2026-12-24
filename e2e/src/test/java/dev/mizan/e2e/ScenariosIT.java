package dev.mizan.e2e;

import org.junit.platform.suite.api.IncludeEngines;
import org.junit.platform.suite.api.SelectPackages;
import org.junit.platform.suite.api.Suite;

/** Runs every scenario in src/test/resources/features. How they run is set in junit-platform.properties. */
@Suite
@IncludeEngines("cucumber")
@SelectPackages("features")
class ScenariosIT {}
