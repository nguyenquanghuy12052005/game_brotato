# KH-08 Regression Summary

- Result: PASS
- Unity: 6000.3.25f1
- Full regression: 830 PASS, 0 FAIL, 0 SKIP.
- Build Foundation: PASS; scene validation: PASS.
- Runtime Console errors: none captured.
- Feedback checks: five generated WAVs loaded, throw/embed/Victory events exercised, particle bursts and result-card animation completed, effects cleaned up, and feedback disable/re-enable did not duplicate bursts.
- Historical baseline KH-04 user evidence (12/12) remains separate from this automated run.
- Performance matrix: `KH08_Performance_Report.csv`; Editor collision-query mean 0.044–0.160 ms across the measured 2/5/10 embedded knife and 15/30/60 speed cases. GC allocation and player-build FPS were not measured.
- Limitation: audio PlayOneShot was exercised in headless Play Mode; audible quality has not been judged on physical speakers.

See `KH08_Automated_Test_Report.md` and the Edit/Play XML files for details.
