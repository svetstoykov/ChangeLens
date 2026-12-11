(class name: [(constant) (scope_resolution name: (constant))] @symbol.name) @symbol.type
(module name: [(constant) (scope_resolution name: (constant))] @symbol.name) @symbol.module
(method name: (_) @symbol.name @test.name) @symbol.method @test.declaration
(singleton_method name: (_) @symbol.name @test.name) @symbol.method @test.declaration
(assignment left: (constant) @symbol.name) @symbol.constant
(call method: (identifier) @test.callee
  arguments: (argument_list . (string) @test.name)) @test.declaration
(call method: (identifier) @reference.import_callee
  arguments: (argument_list . (string (string_content) @reference.import_target)))
(call method: (_) @reference.call)
(call receiver: (constant) @reference.container method: (_) @reference.call)
(identifier) @reference.identifier
(constant) @reference.identifier
