package dev.mizan.e2e.framework;

import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.fields;
import static com.tngtech.archunit.lang.syntax.ArchRuleDefinition.noClasses;
import static com.tngtech.archunit.library.dependencies.SlicesRuleDefinition.slices;

import com.tngtech.archunit.core.domain.JavaClasses;
import com.tngtech.archunit.core.importer.ClassFileImporter;
import org.testng.annotations.Test;

/** The rules that keep this project easy to change, however many scenarios it will have. */
public class ArchitectureTest {
    private final JavaClasses classes = new ClassFileImporter().importPackages("dev.mizan.e2e");

    @Test
    public void stepsSayWhatHappensAndPagesKnowHow() {
        noClasses()
                .that()
                .resideInAPackage("..steps..")
                .should()
                .dependOnClassesThat()
                .resideInAnyPackage("org.openqa.selenium..", "io.restassured..")
                .because("a scenario must not break when the site is built in another way")
                .check(classes);
    }

    @Test
    public void onlyTheBrowserPackageDrivesTheBrowser() {
        noClasses()
                .that()
                .resideOutsideOfPackages("..browser..", "..accessibility..")
                .should()
                .dependOnClassesThat()
                .haveNameMatching("org\\.openqa\\.selenium\\.(?!By$).*")
                .because("waiting for the page is done in one place, where it is done right")
                .check(classes);
    }

    @Test
    public void nobodySleeps() {
        noClasses()
                .should()
                .callMethod(Thread.class, "sleep", long.class)
                .orShould()
                .callMethod(Thread.class, "sleep", java.time.Duration.class)
                .because("a fixed pause is too short on a bad day and wasted on all others")
                .check(classes);
    }

    @Test
    public void scenariosShareNothingThatCanChange() {
        fields().that()
                .areStatic()
                .should()
                .beFinal()
                .because("scenarios run at the same time")
                .check(classes);
    }

    @Test
    public void packagesDoNotDependOnEachOtherInCircles() {
        slices().matching("dev.mizan.e2e.(*)..").should().beFreeOfCycles().check(classes);
    }
}
