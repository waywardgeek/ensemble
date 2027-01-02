"""Retained CP24. Python judges public projections; Adapter.cs only invokes the supplied library."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
from xml.sax.saxutils import quoteattr

HERE = Path(__file__).resolve().parent
DOTNET = os.environ.get('DOTNET', 'dotnet')
ASTRA = 'gpt-6.3-astra'
CASES = [dict(model=model, billing=billing, key='fake' if billing == 'ApiKey' else '',
              tool=False, primary='Stable Ω\nline two', skill=skill, user='User text: keep me here', temporary='Only this turn')
         for model, billing, skill in [(ASTRA, 'Codex', ''), (ASTRA, 'Codex', 'Manual ✅'),
                                       ('gpt-6-astra', 'Codex', ''), (ASTRA, 'ApiKey', '')]]


CASES.extend([dict(CASES[0], tool=True), dict(CASES[2], tool=True)])


CASES.extend([dict(selection='new', model=ASTRA), dict(selection='old', model='gpt-6-astra'),
              dict(selection='future', model='fixture', flag=True),
              dict(selection='legacy', model='fixture', flag=False)])


def collect(project):
    with tempfile.TemporaryDirectory() as directory:
        root = Path(directory)
        (root / 'Program.cs').write_bytes((HERE / 'Adapter.cs').read_bytes())
        (root / 'Adapter.csproj').write_text(f'''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup><ItemGroup><ProjectReference Include={quoteattr(str(project.resolve()))}/></ItemGroup></Project>''')
        (root / 'NuGet.Config').write_text('<configuration><packageSources><clear/></packageSources></configuration>')
        for command in [['restore', '--configfile', 'NuGet.Config'], ['build', '--no-restore']]:
            subprocess.run([DOTNET, *command, '--tl:off', '-v:q'], cwd=root, check=True, timeout=120)
        run = subprocess.run([DOTNET, 'bin/Debug/net10.0/Adapter.dll'], cwd=root, check=False,
                             input=json.dumps(CASES), capture_output=True, text=True, timeout=30)
        if run.returncode != 0:
            raise ValueError(f'Adapter exit {run.returncode}: {run.stderr[:1000]}')
        if run.stderr or len(run.stdout.splitlines()) != len(CASES):
            raise ValueError('unexpected adapter output')
        return [json.loads(line) for line in run.stdout.splitlines()]


def check(case, result):
    if 'selection' in case:
        enabled = case.get('flag', case['model'] == ASTRA)
        expected = [{'type': 'message', 'role': 'developer', 'content': [
            {'type': 'input_text', 'text': 'Switch guidance'}]}] if enabled else []
        if (result['model'] != case['model'] or result['input'] != expected or
                result['instructions'] != ('' if enabled else 'Switch guidance')):
            raise ValueError('wrong projection after selection ' + case['selection'])
        print('PASS CP24/switch/' + case['selection'])
        return
    stable = case['skill'] or case['primary']
    split = case['billing'] == 'Codex' and case['model'] == ASTRA
    if case["tool"]:
        stable = result["saved"]["system_prompt"]
    label = case['billing'] + '/' + case['model'] + ('/skill' if case['skill'] else '/plain')
    def require(condition, why):
        if not condition:
            raise ValueError(f'{label}: {why}')
    if case['tool']:
        label += '/tool'
        require(stable.endswith('Full output is retained at output_path; inline truncation does not stop the job.'),
                'truncated tool policy')
        require(stable.startswith(case['primary'] + '\n\nBefore each tool batch'), 'missing tool policy')
        require(result['first']['tools'][0]['tools'][0]['name'] == 'read_file', 'missing declaration')
    require(result['first'] == result['replay'], 'replay changed')
    require(result['saved']['system_prompt'] == stable, 'documentary prompt lost')
    for turn, suffix in [('first', ''), ('second', case['temporary'])]:
        wire = result[turn]
        require(wire['model'] == case['model'] and wire['store'] is False, 'route or storage changed')
        require(wire.get('prompt_cache_key') == 'synthetic-key', 'cache key changed')
        require('prompt_cache_options' not in wire and 'prompt_cache_breakpoint' not in json.dumps(wire), 'unsupported markers')
        messages = wire['input']
        require(len(messages) == 3 + int(split), 'wrong message count')
        if split:
            require(messages[0] == {'type':'message', 'role':'developer',
                    'content':[{'type':'input_text', 'text':stable}]}, 'wrong developer prefix')
        require(messages[-3]['role'] == 'user' and messages[-3]['content'] == [{'type':'input_text','text':case['user']}], 'user changed')
        require([m['role'] for m in messages[-2:]] == ['assistant', 'user'] and
                [m['content'][0]['text'] for m in messages[-2:]] == ['Prior answer', 'Next turn'], 'history changed')
        expected = suffix if split else stable + ('\n\n' + suffix if suffix else '')
        require(wire['instructions'] == expected, 'wrong turn guidance')
    print('PASS CP24/' + label)


if __name__ == '__main__':
    observations = collect(Path(sys.argv[1]))
    if observations[4]['saved']['system_prompt'] != observations[5]['saved']['system_prompt']:
        raise ValueError('different tool policy by model')
    for fixture, observation in zip(CASES, observations):
        check(fixture, observation)
