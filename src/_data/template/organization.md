# Organization: `{{v-org-name}}`

## Specs

### Description
```
{{v-org-description}}
```

### System Prompt
```
{{system-prompt}}
```

> `default`

### Role: `{{v-role-name}}`

#### Description
```
{{v-role-description}}
```

#### Prompt
```
{{v-role-prompt}}
```

#### Permissions

##### Allowed Inbound Roles
- `{{role}}`
- `$role:*`
- `$user:*`
- `$user:name`

##### Can Notify User
`{{v-allowed-to-notify-user}}`

##### Allowed Plugins

- `memory`
- `roles`
- `tickets`
- `users`
- `utils`
- `$plugin:*`

#### Model Options

| Key                   | Value     |
|-----------------------|-----------|
| `Provider`            | `OpenAI`  |
| `ModelId`             | `gpt-4o`  |
| `ReasoningEffort`     | `medium`  |
| `Temperature`         | `0.5`     |
| `TopP`                | `0.5`     |
| `FrequencyPenalty`    | `0`       |
| `MaxTokens`           | `2048`    |

## Design Notes

Put here your design choices and rationale for your organization.
