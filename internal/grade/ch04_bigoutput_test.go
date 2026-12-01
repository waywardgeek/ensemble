package grade

import (
	"encoding/json"
	"fmt"
	"strings"
	"testing"

	"github.com/waywardgeek/ensemble/internal/fakevendor"
)

// Retained: Job artifacts preserve tool output, not copies of source inputs.
func TestCh4BigOutputNumberedReads(t *testing.T) {
	cases := []struct {
		name, defect string
		pass         bool
	}{
		{"valid", "", true},
		{"raw source artifact", "raw", false},
		{"ignored default budget", "uncapped", false},
		{"wrong continuation", "continuation", false},
		{"partial source line", "partial", false},
		{"ignored explicit budget", "override", false},
		{"double numbered recovery", "double", false},
		{"file differs from result", "artifact", false},
		{"shell capture truncated", "shell", false},
		{"small shell cap ignored", "small", false},
	}
	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			res := ch4BigOutputFixture(tc.defect)
			got := checkBigOutput(res)
			expected := map[string]string{
				"raw": "must provide one original-source", "uncapped": "exceeds 16384",
				"continuation": "consecutive complete", "partial": "extra or partial",
				"override": "explicit 40000-byte", "double": "source-range recovery",
				"artifact": "Job file/count", "shell": "only 1 bytes", "small": "inline result must be cut",
			}
			if fragment := expected[tc.defect]; fragment != "" && !strings.Contains(strings.Join(got.Details, "\n"), fragment) {
				t.Fatalf("missing intended diagnostic %q: %+v", fragment, got)
			}
			if got.Passed != tc.pass {
				t.Fatalf("passed=%v want=%v: %+v", got.Passed, tc.pass, got)
			}
		})
	}
}

func ch4BigOutputFixture(defect string) *Ch4Result {
	var source strings.Builder
	for i := 0; i < 16000; i++ {
		fmt.Fprintf(&source, "BIG line %05d %s\n", i, strings.Repeat("y", 56))
	}
	big := []byte(source.String())
	s := &Ch4Session{Ch3Session: &Ch3Session{Answers: []string{"finished"}}, IO: map[string][]byte{}, Big: big}
	var blocks []any
	add := func(id, text string, file []byte) {
		locator := fmt.Sprintf("cr/io/%d", len(s.IO)+1)
		s.IO[fmt.Sprint(len(s.IO)+1)] = file
		blocks = append(blocks, map[string]any{"type": "tool_result", "tool_use_id": id, "content": text, "is_error": false})

		s.Log = append(s.Log, Ch2LogLine{Type: "tool_returned", Data: map[string]any{"tool": map[string]any{"callid": id, "job": map[string]any{"handle": float64(len(s.IO)), "status": "done", "bytes": float64(len(file)), "output": map[string]any{"locator": locator}}}}})

	}
	flood := []byte("FLOOD line 000000\n" + strings.Repeat("X", 1200000) + fmt.Sprintf("\nFLOOD line %06d\n", ch4FloodLines-1))
	file := flood
	if defect == "shell" {
		file = []byte("X")
	}
	add("toolu_bo_flood", fmt.Sprintf("%d bytes, full output at cr/io/1", len(file)), file)
	small := fmt.Sprintf("%d bytes, full output at cr/io/2", len(flood))
	if defect == "small" {
		small += strings.Repeat("x", 5000)
	}
	add("toolu_bo_small", small, flood)
	prefix := ""
	for next := 2; next < 16000; next++ {
		candidate := ch4NumberedSource(big, 1, next-1) + fmt.Sprintf("[read limited; continue with start_line=%d]\n", next)
		if len(candidate) > 16384 {
			break
		}
		prefix = candidate
	}
	switch defect {
	case "raw":
		prefix = string(big)
	case "uncapped":
		prefix = ch4NumberedSource(big, 1, 400) + "[read limited; continue with start_line=401]\n"
	case "continuation":
		prefix = strings.Replace(prefix, "start_line=", "start_line=1", 1)
	case "partial":
		prefix = strings.Replace(prefix, "[read limited", "BROKEN SOURCE[read limited", 1)
	}
	defaultFile := []byte(prefix)
	if defect == "artifact" {
		defaultFile = []byte("different")
	}
	add("toolu_bo_read", prefix, defaultFile)
	large := ch4NumberedSource(big, 1, 400)
	if defect == "override" {
		large = prefix
	}
	add("toolu_bo_read_large", large, []byte(large))
	recovery := ch4NumberedSource(big, 301, 310)
	if defect == "double" {
		recovery = "1: " + recovery
	}
	add("toolu_bo_read_range", recovery, []byte(recovery))
	body, _ := json.Marshal(map[string]any{"messages": []any{map[string]any{"role": "user", "content": blocks}}})
	s.Requests = []fakevendor.Recorded{{Vendor: "anthropic", Body: body}}
	return &Ch4Result{BigOutput: s}
}

// Retained: explicit overrides must never accidentally replace the default probe.
func TestCh4BigOutputReadRequests(t *testing.T) {
	expected := map[string]string{
		"toolu_bo_read":       `{"path":"big.txt"}`,
		"toolu_bo_read_large": `{"path":"big.txt","start_line":1,"end_line":400,"max_output_bytes":40000}`,
		"toolu_bo_read_range": `{"path":"big.txt","start_line":301,"end_line":310}`,
	}
	for _, reply := range ch4BigOutputReplies(nil) {
		want, ok := expected[reply.ToolID]
		if !ok {
			continue
		}
		var gotArgs, wantArgs map[string]any
		if err := json.Unmarshal([]byte(reply.ToolArgs), &gotArgs); err != nil {
			t.Fatal(err)
		}
		if err := json.Unmarshal([]byte(want), &wantArgs); err != nil {
			t.Fatal(err)
		}
		gotJSON, _ := json.Marshal(gotArgs)
		wantJSON, _ := json.Marshal(wantArgs)
		if reply.ToolName != "read_file" || string(gotJSON) != string(wantJSON) {
			t.Fatalf("%s: unexpected read declaration: %+v", reply.ToolID, reply)
		}
		delete(expected, reply.ToolID)
	}
	if len(expected) != 0 {
		t.Fatalf("missing read probes: %v", expected)
	}
}
