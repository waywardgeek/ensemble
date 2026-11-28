from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "fiction-workflow"))
from server import Workflow, Server

if __name__ == "__main__":
    workflow = Workflow(sys.argv[1])
    server = Server("fiction-examples-memory-trial")
    server.tool("continue_examples_memory_trial", "Continue the separately configured literary-examples fiction trial.",
                {"type": "object", "properties": {}, "additionalProperties": False})(workflow.continue_book)
    server.run()
